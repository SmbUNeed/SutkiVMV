using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SutkiVMVCS.Data;
using SutkiVMVCS.Data.Models;
using SutkiVMVCS.Domain.Enums;
using SutkiVMVCS.DTOs.Bookings;
using SutkiVMVCS.DTOs.Payments;
using SutkiVMVCS.Services.Shared;
using SutkiVMVCS.Services.YooKassa;

namespace SutkiVMVCS.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BookingsController : ControllerBase
{
    private readonly AppDbContext _context;
    public BookingsController(AppDbContext context)
    {
        _context = context;
    }

    // GET /api/bookings — для административной панели
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IEnumerable<AdminBookingDto>>> GetAll()
    {
        var bookings = await _context.Bookings
            .Include(b => b.Apartment)
            .Include(b => b.Client)
            .Include(b => b.Payments)
            .OrderByDescending(b => b.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        return Ok(bookings.Select(ToAdminDto));
    }

    // GET /api/bookings/apartment/{apartmentId}
    [HttpGet("apartment/{apartmentId:int}")]
    public async Task<ActionResult<IEnumerable<BookingDto>>> GetByApartment(int apartmentId)
    {
        var bookings = await _context.Bookings
            .Where(b => b.ApartmentId == apartmentId)
            .OrderBy(b => b.StartDate)
            .AsNoTracking()
            .ToListAsync();

        return Ok(bookings.Select(b => new BookingDto
        {
            Id = b.Id,
            StartDate = b.StartDate,
            EndDate = b.EndDate,
            Status = b.Status.ToString()
        }));
    }

    // GET /api/bookings/client/{clientId}
    [HttpGet("client/{clientId:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IEnumerable<AdminBookingDto>>> GetByClient(int clientId)
    {
        var bookings = await _context.Bookings
            .Where(b => b.ClientId == clientId)
            .Include(b => b.Apartment)
            .Include(b => b.Client)
            .Include(b => b.Payments)
            .OrderByDescending(b => b.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        return Ok(bookings.Select(ToAdminDto));
    }

    // POST /api/bookings — создание брони администратором
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<AdminBookingDto>> Create(CreateBookingDto dto, BookingService bookingService, CancellationToken ct)
    {
        if (dto.StartDate >= dto.EndDate)
            return BadRequest(new { message = "Дата заезда должна быть раньше даты выезда" });

        var apartment = await _context.Apartments.FindAsync(new object[] { dto.ApartmentId }, ct);
        if (apartment == null || apartment.IsDeleted)
            return NotFound(new { message = "Квартира не найдена" });

        var client = await _context.Clients.FindAsync(new object[] { dto.ClientId }, ct);
        if (client == null)
            return NotFound(new { message = "Клиент не найден" });

        var (booking, error) = await bookingService.CreateAsync(
            apartment, dto.ClientId, dto.Guests, dto.StartDate, dto.EndDate, BookingSource.AdminManual, ct, BookingStatus.Confirmed, price: dto.AdminPrice);
        if (booking == null) return Conflict(new { message = error });

        return Ok();
    }

    // PATCH /api/bookings/{id}/status — изменить статус (confirm / cancel)
    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> ChangeStatus(int id, [FromBody] ChangeStatusDto dto, CancellationToken ct)
    {
        var booking = await _context.Bookings.FindAsync(id, ct);
        if (booking == null) return NotFound();

        var allowed = new[] { "Pending", "Confirmed", "Canceled" };
        if (!allowed.Contains(dto.Status.ToLower()))
            return BadRequest(new { message = $"Недопустимый статус. Допустимы: {string.Join(", ", allowed)}" });

        booking.Status = Enum.Parse<BookingStatus>(dto.Status);
        await _context.SaveChangesAsync(ct);
        return NoContent();
    }

    // PATCH /api/bookings/{id}/cancel — быстрая отмена (обратная совместимость)
    [HttpPatch("{id:int}/cancel")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Cancel(int id, CancellationToken ct)
    {
        var booking = await _context.Bookings.FindAsync(id, ct);
        if (booking == null) return NotFound();
        if (booking.Status == BookingStatus.Canceled)
            return BadRequest(new { message = "Бронирование уже отменено" });

        booking.Status = BookingStatus.Canceled;
        await _context.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPatch("{id:int}/confirm")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Confirm(int id, CancellationToken ct)
    {
        var booking = await _context.Bookings.FindAsync(id, ct);
        if (booking == null) return NotFound();
        if (booking.Status == BookingStatus.Confirmed)
            return BadRequest(new { message = "Бронирование уже подтверждено" });

        booking.Status = BookingStatus.Confirmed;
        await _context.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Update(int id, [FromBody] CreateBookingDto dto, CancellationToken ct)
    {
        var booking = await _context.Bookings.FindAsync(new object[] { id }, ct);
        if (booking == null) return NotFound();

        var apartment = await _context.Apartments.FindAsync(new object[] { dto.ApartmentId }, ct);
        if (apartment == null) return BadRequest("Квартира не найдена");

        var s = dto.StartDate.ToUniversalTime();
        var e = dto.EndDate.ToUniversalTime();

        if (dto.StartDate >= dto.EndDate) return BadRequest("Дата заезда должна быть раньше даты выезда");

        bool busy =
            await _context.Bookings.AnyAsync(b =>
                b.Id != id && b.ApartmentId == dto.ApartmentId && b.Status != BookingStatus.Confirmed &&
                b.StartDate < e && b.EndDate > s, ct) ||
            await _context.ExternalBookings.AnyAsync(x =>
                x.ApartmentId == dto.ApartmentId && x.StartDate < e && x.EndDate > s, ct);
        if (busy) return Conflict("Квартира занята в выбранные даты");

        var rules = await _context.PriceRules.ToListAsync(ct);
        var basePrice = PricingService.CalculateTotal(s, e, dto.Guests, apartment, rules);
        var total = dto.AdminPrice ?? (booking.DiscountAmount > 0 ? Math.Max(basePrice - booking.DiscountAmount, 0) : basePrice);

        if (total < 0 || total > basePrice) return BadRequest("Некорректная цена");
        if (booking.PaidAmount > 0 && total != booking.TotalPrice) return BadRequest("Бронь уже оплачена");

        booking.ApartmentId = dto.ApartmentId;
        booking.ClientId = dto.ClientId;
        booking.StartDate = s;
        booking.EndDate = e;
        booking.Guests = dto.Guests;
        booking.BasePrice = basePrice;
        booking.TotalPrice = total;
        booking.DiscountAmount = basePrice - total;
        booking.PrepaymentAmount = PricingService.CalculatePrepayment(s, dto.Guests, apartment, rules, basePrice, total);
        if (booking.DiscountAmount > 0 && booking.Status == BookingStatus.Pending) booking.Status = BookingStatus.AwaitingPayment;

        await _context.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Delete(int id, CancellationToken ct)
    {
        var booking = await _context.Bookings.FindAsync(id, ct);
        if (booking == null) return NotFound();
        _context.Bookings.Remove(booking);
        await _context.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpGet("{id:int}/public/{token}")]
    [AllowAnonymous]
    public async Task<ActionResult> GetPublicBooking(int id, string token, CancellationToken ct)
    {
        var booking = await _context.Bookings
            .Include(b => b.Client)
            .Include(b => b.Payments)
            .Include(b => b.Apartment)
                .ThenInclude(a => a.ApartmentGallery)
            .Include(b => b.Apartment)
                .ThenInclude(a => a.ApartmentAmenities)
                    .ThenInclude(aa => aa.Amenity)
            .Include(b => b.Apartment)
                .ThenInclude(a => a.Rules)
                    .ThenInclude(r => r.Rule)
            .Include(b => b.Apartment)
                .ThenInclude(a => a.Nearby)
                    .ThenInclude(n => n.NearbyPlace)
            .FirstOrDefaultAsync(b => b.Id == id, ct);

        if (booking == null || booking.PublicToken != token)
        {
            return NotFound(new { message = "Бронирование не найдено или ссылка недействительна" });
        }

        var apt = booking.Apartment;

        var result = new
        {
            id = booking.Id,
            status = booking.Status.ToString(),
            startDate = booking.StartDate,
            endDate = booking.EndDate,
            guests = booking.Guests,
            prepaymentAmount = booking.PrepaymentAmount,
            paidAmount = booking.PaidAmount,
            remainingAmount = booking.RemainingAmount,
            canPay = GetPayBlockReason(booking) == null,
            hasPendingPayment = HasActivePendingPayment(booking),
            totalPrice = booking.TotalPrice,
            fullName = booking.Client?.FullName ?? "Гость",
            apartment = new
            {
                apt.Id,
                apt.Title,
                apt.Description,
                apt.Area,
                apt.RoomsCount,
                apt.Guests,
                apt.MainImage,

                ApartmentGallery = apt.ApartmentGallery
                    .Where(g => g != null)
                    .Select(g => new { g.Id, g.ImagePath, g.IsMain })
                    .ToList(),

                ApartmentAmenities = apt.ApartmentAmenities
                    .Where(aa => aa.Amenity != null)
                    .Select(aa => new { aa.Amenity.Id, aa.Amenity.Name, aa.Amenity.Icon })
                    .ToList(),

                Rules = apt.Rules
                    .Where(r => r.Rule != null)
                    .Select(r => new { r.Rule.Id, r.Rule.Text, r.Rule.Icon })
                    .ToList(),

                Nearby = apt.Nearby
                    .Where(n => n.NearbyPlace != null)
                    .Select(n => new
                    {
                        n.NearbyPlace.Id,
                        n.NearbyPlace.Name,
                        n.NearbyPlace.Icon,
                        n.NearbyPlace.WikiPlaceId,
                        n.Distance
                    })
                    .ToList()
            }
        };

        return Ok(result);
    }

    [HttpPost("{id:int}/public/{token}/pay")]
    [AllowAnonymous]
    public async Task<IActionResult> PayPublic(
    int id, string token, [FromBody] PayPublicRequest dto,
    IYooKassaService yooKassa, CancellationToken ct)
    {
        var booking = await _context.Bookings
            .Include(b => b.Apartment)
            .Include(b => b.Payments)
            .Include(b => b.Client)
            .FirstOrDefaultAsync(b => b.Id == id, ct);

        // 404 и для несуществующей брони, и для неверного токена
        if (booking == null || booking.PublicToken != token)
            return NotFound(new { message = "Бронирование не найдено или ссылка недействительна" });

        var reason = GetPayBlockReason(booking);
        if (reason != null)
            return BadRequest(new { message = reason });

        if (HasActivePendingPayment(booking))
            return Conflict(new { message = "Платёж уже создан. Завершите его или подождите немного." });

        if (string.IsNullOrWhiteSpace(booking.Client?.Email) &&
            string.IsNullOrWhiteSpace(booking.Client?.PhoneNumber))
            return BadRequest(new { message = "Не указаны контакты для чека. Обратитесь в поддержку." });

        decimal remaining = booking.RemainingAmount;
        decimal amountToCharge;
        PaymentType paymentType;

        if (booking.PaidAmount > 0)
        {
            paymentType = PaymentType.Balance;
            amountToCharge = remaining;
        }
        else if (dto.PayInFull
                 || booking.PrepaymentAmount <= 0
                 || booking.PrepaymentAmount >= remaining)
        {
            paymentType = PaymentType.Full;
            amountToCharge = remaining;
        }
        else
        {
            paymentType = PaymentType.Prepayment;
            amountToCharge = booking.PrepaymentAmount;
        }

        var result = await yooKassa.CreatePaymentAsync(
            booking,
            $"Бронь #{booking.Id} — {booking.Apartment.Title}",
            amountToCharge,
            booking.Client!.PhoneNumber,
            booking.Client.Email,
            ct);

        if (!result.Success || result.PaymentId == null)
            return BadRequest(new { message = result.Error });

        _context.Payments.Add(new Payment
        {
            BookingId = booking.Id,
            PaymentId = result.PaymentId,
            Paid = amountToCharge,
            Status = PaymentStatus.Pending,
            Type = paymentType,
            CreatedAt = DateTime.UtcNow
        });
        await _context.SaveChangesAsync(ct);

        return Ok(new { url = result.ConfirmationUrl, paymentId = result.PaymentId, amount = amountToCharge });
    }

    private static string? GetPayBlockReason(Booking b)
    {
        if (b.Status == BookingStatus.Canceled)
            return "Бронь отменена";
        if (b.RemainingAmount <= 0)
            return "Бронь полностью оплачена";
        if (b.EndDate.Date < DateTime.UtcNow.Date)
            return "Срок бронирования истёк";
        if (b.Status == BookingStatus.Pending && b.CreatedAt < DateTime.UtcNow.AddHours(-24))
            return "Срок бронирования истёк";
        return null;
    }

    private static bool HasActivePendingPayment(Booking b) =>
        b.Payments.Any(p => p.Status == PaymentStatus.Pending
                         && p.CreatedAt > DateTime.UtcNow.AddMinutes(-60));

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static AdminBookingDto ToAdminDto(Booking b) => new()
    {
        Id = b.Id,
        ApartmentId = b.ApartmentId,
        ApartmentTitle = b.Apartment?.Title ?? "",
        ClientId = b.ClientId,
        ClientTag = b.Client?.AdminTag ?? "",
        ClientName = b.Client?.FullName ?? "",
        ClientPhone = b.Client?.PhoneNumber ?? "",
        StartDate = b.StartDate,
        EndDate = b.EndDate,
        TotalPrice = b.TotalPrice,
        BasePrice = b.BasePrice,
        DiscountAmount = b.DiscountAmount,
        PrepaymentAmount = b.PrepaymentAmount,
        PaidAmount = b.PaidAmount,
        Status = b.Status.ToString(),
        Source = b.Source.ToString(),
        CreatedAt = b.CreatedAt,
        Guests = b.Guests,
        PublicToken = b.PublicToken
    };
}