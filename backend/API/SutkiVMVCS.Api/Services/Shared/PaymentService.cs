using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SutkiVMVCS.Data;
using SutkiVMVCS.Data.Models;
using SutkiVMVCS.Domain.Enums;
using SutkiVMVCS.DTOs.Bookings;
using SutkiVMVCS.DTOs.Payments;
using SutkiVMVCS.Services.YooKassa;

namespace SutkiVMVCS.Services.Shared;

public class PaymentService
{
    private readonly AppDbContext _context;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IYooKassaService _yooKassa;

    public PaymentService(
        AppDbContext context,
        IServiceScopeFactory scopeFactory,
        IYooKassaService yooKassa)
    {
        _context = context;
        _scopeFactory = scopeFactory;
        _yooKassa = yooKassa;
    }

    public async Task<List<Payment>> GetAllPaymentsAsync(CancellationToken ct) =>
        await _context.Payments.AsNoTracking().ToListAsync(ct);

    public async Task<ServiceResult<object>> CreateCashPaymentAsync(CreateAdminPaymentDto dto, CancellationToken ct)
    {
        var booking = await _context.Bookings
            .Include(b => b.Payments)
            .FirstOrDefaultAsync(b => b.Id == dto.BookingId, ct);

        if (booking == null)
            return ServiceResult<object>.Fail("Бронь не найдена", 404);

        if (booking.RemainingAmount < dto.PaidAmount)
            return ServiceResult<object>.Fail("Платеж должен быть меньше чем остаток для полной оплаты брони", 400);

        var payment = new Payment
        {
            BookingId = dto.BookingId,
            CreatedAt = DateTime.UtcNow,
            PaidAt = DateTime.UtcNow,
            Paid = dto.PaidAmount,
            Status = PaymentStatus.Succeeded,
            Type = PaymentType.Cash,
        };

        _context.Payments.Add(payment);
        await _context.SaveChangesAsync(ct);

        return ServiceResult<object>.Ok(new { payment.Id }, 201);
    }

    public async Task<ServiceResult<object>> UpdateCashPaymentAsync(int id, CreateAdminPaymentDto dto, CancellationToken ct)
    {
        var booking = await _context.Bookings
            .Include(b => b.Payments)
            .FirstOrDefaultAsync(b => b.Id == dto.BookingId, ct);

        if (booking == null)
            return ServiceResult<object>.Fail("Бронь не найдена", 404);

        if (booking.RemainingAmount < dto.PaidAmount)
            return ServiceResult<object>.Fail("Платеж должен быть меньше чем остаток для полной оплаты брони", 400);

        var payment = await _context.Payments.FindAsync([id], ct);
        if (payment == null)
            return ServiceResult<object>.Fail("Платеж не найден", 404);

        payment.PaidAt = DateTime.UtcNow;
        payment.Paid = dto.PaidAmount;

        await _context.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { payment.Id }, 201);
    }

    public async Task<ServiceResult<object>> DeleteCashPaymentAsync(int id, CancellationToken ct)
    {
        var payment = await _context.Payments.FindAsync([id], ct);
        if (payment == null)
            return ServiceResult<object>.Fail("Платеж не найден", 404);

        if (payment.Type != PaymentType.Cash && payment.Status == PaymentStatus.Succeeded)
            return ServiceResult<object>.Fail("Нельзя удалить подтвержденный платеж от ЮКасса", 400);

        _context.Payments.Remove(payment);
        await _context.SaveChangesAsync(ct);

        return ServiceResult<object>.Ok(new { }, 204);
    }

    public async Task<List<Payment>> GetPaymentsByBookingAsync(int bookingId, CancellationToken ct) =>
        await _context.Payments
            .AsNoTracking()
            .Where(p => p.BookingId == bookingId)
            .ToListAsync(ct);

    public async Task<ServiceResult<object>> CreatePaymentAsync(CreatePaymentDto dto, CancellationToken ct)
    {
        var booking = await _context.Bookings
            .Include(b => b.Apartment)
            .Include(b => b.Payments)
            .Include(b => b.Client)
            .FirstOrDefaultAsync(b => b.Id == dto.BookingId, ct);

        if (booking == null)
            return ServiceResult<object>.Fail("Бронь не найдена", 404);

        if (booking.Status == BookingStatus.Canceled)
            return ServiceResult<object>.Fail("Бронь отменена", 400);

        decimal remaining = booking.RemainingAmount;
        if (remaining == 0)
            return ServiceResult<object>.Fail("Бронь полностью оплачена", 400);

        decimal amountToCharge = remaining;
        PaymentType paymentType;

        if (booking.PaidAmount > 0)
            paymentType = PaymentType.Balance;
        else if (dto.PayInFull)
            paymentType = PaymentType.Full;
        else
        {
            paymentType = PaymentType.Prepayment;
            amountToCharge = booking.PrepaymentAmount;
        }

        var result = await _yooKassa.CreatePaymentAsync(
            booking,
            $"Бронь #{booking.Id} — {booking.Apartment.Title}",
            amountToCharge,
            booking.Client.PhoneNumber,
            booking.Client.Email,
            ct);

        if (!result.Success || result.PaymentId == null)
            return ServiceResult<object>.Fail(result.Error ?? "Ошибка создания платежа", 400);

        var payment = new Payment
        {
            BookingId = booking.Id,
            PaymentId = result.PaymentId,
            Paid = amountToCharge,
            Status = PaymentStatus.Pending,
            Type = paymentType,
            CreatedAt = DateTime.UtcNow,
            Url = result.ConfirmationUrl
        };

        _context.Payments.Add(payment);
        await _context.SaveChangesAsync(ct);

        return ServiceResult<object>.Ok(new
        {
            url = result.ConfirmationUrl,
            paymentId = result.PaymentId,
            amount = amountToCharge
        });
    }

    public async Task<ServiceResult<object>> BookGuestAsync(GuestBookingDto dto, CancellationToken ct)
    {
        if (dto.StartDate >= dto.EndDate)
            return ServiceResult<object>.Fail("Дата заезда должна быть раньше даты выезда", 400);

        if (string.IsNullOrWhiteSpace(dto.PhoneNumber) || string.IsNullOrWhiteSpace(dto.FullName))
            return ServiceResult<object>.Fail("Укажите имя и телефон", 400);

        var apartment = await _context.Apartments.FindAsync([dto.ApartmentId], ct);
        if (apartment == null || !apartment.IsActive || apartment.IsDeleted)
            return ServiceResult<object>.Fail("Квартира не найдена или недоступна", 404);

        string? phoneNumber = PhoneHelper.Normalize(dto.PhoneNumber);
        if (phoneNumber == null)
            return ServiceResult<object>.Fail("Некорректный номер телефона", 400);

        var start = dto.StartDate.ToUniversalTime();
        var end = dto.EndDate.ToUniversalTime();

        bool overlap = await _context.Bookings.AnyAsync(b =>
            b.ApartmentId == dto.ApartmentId &&
            b.Status != BookingStatus.Canceled &&
            b.StartDate < end &&
            b.EndDate > start, ct);

        bool externalOverlap = await _context.ExternalBookings.AnyAsync(e =>
            e.ApartmentId == dto.ApartmentId &&
            e.StartDate < end &&
            e.EndDate > start, ct);

        if (overlap || externalOverlap)
            return ServiceResult<object>.Fail("Квартира занята в выбранные даты", 409);

        var client = await _context.ClientsTrigramsFirstOrDefault(
            c => c.PhoneNumberTrigram, c => c.PhoneNumber, phoneNumber);

        if (client != null && client.InBlackList)
            return ServiceResult<object>.Fail("Бронирование недоступно. Обратитесь в поддержку.", 400);

        if (client == null)
        {
            client = new Client
            {
                FullName = dto.FullName.Trim(),
                PhoneNumber = phoneNumber,
                UserId = null,
                InBlackList = false
            };
            _context.Clients.Add(client);
            await _context.SaveChangesAsync(ct);
        }
        else
        {
            client.FullName = dto.FullName.Trim();
        }

        var rules = await _context.PriceRules.ToListAsync(ct);
        decimal total = PricingService.CalculateTotal(dto.StartDate, dto.EndDate, dto.Guests, apartment, rules);
        decimal prepaymentAmount = PricingService.CalculatePrepayment(dto.StartDate, dto.Guests, apartment, rules, total, total);
        decimal amountToCharge = dto.PayInFull ? total : prepaymentAmount;

        var booking = new Booking
        {
            ApartmentId = dto.ApartmentId,
            ClientId = client.Id,
            Guests = dto.Guests,
            StartDate = start,
            EndDate = end,
            TotalPrice = total,
            BasePrice = total,
            PrepaymentAmount = prepaymentAmount,
            Status = BookingStatus.AwaitingPayment,
            Source = BookingSource.SiteGuest,
            CreatedAt = DateTime.UtcNow
        };

        _context.Bookings.Add(booking);
        await _context.SaveChangesAsync(ct);

        var result = await _yooKassa.CreatePaymentAsync(
            booking,
            $"Бронь #{booking.Id} — {apartment.Title}",
            amountToCharge,
            client.PhoneNumber,
            client.Email,
            ct);

        if (!result.Success)
            return ServiceResult<object>.Fail(result.Error ?? "Ошибка создания платежа", 400);

        var payment = new Payment
        {
            PaymentId = result.PaymentId!,
            Booking = booking,
            Status = PaymentStatus.Pending,
            Type = dto.PayInFull ? PaymentType.Full : PaymentType.Prepayment,
            CreatedAt = DateTime.UtcNow,
            Paid = amountToCharge,
            Url = result.ConfirmationUrl
        };

        _context.Payments.Add(payment);
        await _context.SaveChangesAsync(ct);

        return ServiceResult<object>.Ok(new
        {
            url = result.ConfirmationUrl,
            paymentId = result.PaymentId,
            bookingId = booking.Id
        });
    }

    public async Task<ServiceResult<object>> BookAndPayAsync(int userId, UserCreateBookingDto dto, CancellationToken ct)
    {
        var client = await _context.Clients.FirstOrDefaultAsync(c => c.UserId == userId, ct);
        if (client == null)
            return ServiceResult<object>.Fail("Клиент не найден", 404);

        var apartment = await _context.Apartments.FindAsync([dto.ApartmentId], ct);
        if (apartment == null)
            return ServiceResult<object>.Fail("Квартира не найдена", 404);

        var rules = await _context.PriceRules.ToListAsync(ct);
        decimal total = PricingService.CalculateTotal(dto.StartDate, dto.EndDate, dto.Guests, apartment, rules);
        decimal prepaymentAmount = PricingService.CalculatePrepayment(dto.StartDate, dto.Guests, apartment, rules, total, total);
        decimal amountToCharge = dto.PayInFull ? total : prepaymentAmount;

        var booking = new Booking
        {
            ApartmentId = dto.ApartmentId,
            ClientId = client.Id,
            Guests = dto.Guests,
            StartDate = dto.StartDate.ToUniversalTime(),
            EndDate = dto.EndDate.ToUniversalTime(),
            TotalPrice = total,
            BasePrice = total,
            PrepaymentAmount = prepaymentAmount,
            Status = BookingStatus.AwaitingPayment,
            Source = BookingSource.SiteUser,
            CreatedAt = DateTime.UtcNow
        };

        _context.Bookings.Add(booking);
        await _context.SaveChangesAsync(ct);

        var result = await _yooKassa.CreatePaymentAsync(
            booking,
            $"Бронь #{booking.Id} — {apartment.Title}",
            amountToCharge,
            client.PhoneNumber,
            client.Email,
            ct);

        if (!result.Success)
            return ServiceResult<object>.Fail(result.Error ?? "Ошибка создания платежа", 400);

        _context.Payments.Add(new Payment
        {
            PaymentId = result.PaymentId!,
            BookingId = booking.Id,
            Status = PaymentStatus.Pending,
            Type = dto.PayInFull ? PaymentType.Full : PaymentType.Prepayment,
            Paid = amountToCharge,
            CreatedAt = DateTime.UtcNow,
            Url = result.ConfirmationUrl
        });

        await _context.SaveChangesAsync(ct);

        return ServiceResult<object>.Ok(new
        {
            url = result.ConfirmationUrl,
            paymentId = result.PaymentId,
            bookingId = booking.Id
        });
    }

    public async Task HandleWebhookAsync(string body, CancellationToken ct)
    {
        JsonElement json;
        try
        {
            json = JsonDocument.Parse(body).RootElement;
        }
        catch
        {
            return;
        }

        if (!json.TryGetProperty("event", out _) ||
            !json.TryGetProperty("object", out var obj) ||
            !obj.TryGetProperty("id", out var idProp))
        {
            return;
        }

        var paymentId = idProp.GetString();
        if (string.IsNullOrEmpty(paymentId))
            return;

        decimal? webhookAmount = null;
        if (obj.TryGetProperty("amount", out var amountObj) &&
            amountObj.TryGetProperty("value", out var valueElement) &&
            decimal.TryParse(valueElement.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal amount))
        {
            webhookAmount = amount;
        }

        var statusResult = await _yooKassa.GetPaymentStatusAsync(paymentId, ct);
        if (!statusResult.Success || statusResult.BookingId == null)
            return;

        var payment = await _context.Payments
            .Include(p => p.Booking)
                .ThenInclude(b => b.Apartment)
            .Include(p => p.Booking)
                .ThenInclude(b => b.Client)
            .Include(p => p.Booking)
                .ThenInclude(b => b.Payments)
            .FirstOrDefaultAsync(p => p.PaymentId == paymentId, ct);

        if (payment?.Booking == null)
            return;

        var booking = payment.Booking;

        switch (statusResult.Status?.ToLowerInvariant())
        {
            case "succeeded":
                if (payment.Status != PaymentStatus.Succeeded)
                {
                    payment.Status = PaymentStatus.Succeeded;
                    payment.PaidAt = DateTime.UtcNow;

                    if (webhookAmount.HasValue && payment.Paid == 0)
                    {
                        payment.Paid = webhookAmount.Value;
                    }

                    decimal paidAmount = booking.Payments
                        .Where(p => p.Status == PaymentStatus.Succeeded)
                        .Sum(p => p.Paid);

                    if (!booking.Prepaid && booking.PrepaymentAmount > 0 && paidAmount >= booking.PrepaymentAmount)
                    {
                        booking.Prepaid = true;
                    }

                    if (booking.Status == BookingStatus.AwaitingPayment || paidAmount >= booking.TotalPrice)
                    {
                        booking.Status = BookingStatus.Confirmed;
                    }

                    await _context.SaveChangesAsync(ct);
                }

                await NotifyPaidAsync(booking, payment.Type, ct);
                break;

            case "canceled":
                if (payment.Status != PaymentStatus.Canceled)
                {
                    payment.Status = PaymentStatus.Canceled;

                    if (booking.Status == BookingStatus.AwaitingPayment &&
                        !booking.Payments.Any(p => p.Status == PaymentStatus.Succeeded))
                    {
                        booking.Status = BookingStatus.Canceled;
                    }

                    await _context.SaveChangesAsync(ct);
                }
                break;
        }
    }

    private async Task NotifyPaidAsync(Booking booking, PaymentType type, CancellationToken ct)
    {
        string pay = type switch
        {
            PaymentType.Prepayment => "Предоплата",
            PaymentType.Balance => "Доплата",
            PaymentType.Full => "Полная оплата",
            PaymentType.Refund => "Возврат",
            _ => "Операция"
        };

        using var scope = _scopeFactory.CreateScope();
        try
        {
            var max = scope.ServiceProvider.GetRequiredService<IMaxService>();
            await max.SendBookingNotificationAsync(
                $"💳 {pay}\n🏠 {booking.Apartment?.Title}\n" +
                $"👤 {booking.Client?.FullName}  {booking.Client?.PhoneNumber}\n" +
                $"📅 {booking.StartDate:dd.MM.yyyy} — {booking.EndDate:dd.MM.yyyy}\n" +
                $"💰 {booking.TotalPrice:N0} ₽",
                booking.Id);
        }
        catch (Exception ex) { Console.WriteLine($"[Payments] MAX error: {ex.Message}"); }

        try
        {
            var data = new Dictionary<string, string>
            {
                ["bookingId"] = booking.Id.ToString()
            };
            var tokens = await _context.DeviceTokens.Select(t => t.Token).ToListAsync(ct);
            var fcm = scope.ServiceProvider.GetRequiredService<FcmService>();

            foreach (var token in tokens)
            {
                bool isSuccess = await fcm.SendAsync(
                    token,
                    pay,
                    $"{booking.Apartment?.Title ?? ""}: {booking.StartDate:dd.MM} — {booking.EndDate:dd.MM}",
                    data);

                if (!isSuccess)
                {
                    await _context.DeviceTokens.Where(dt => dt.Token == token).ExecuteDeleteAsync(ct);
                }
            }
        }
        catch (Exception ex) { Console.WriteLine($"[Payments] Fcm error: {ex.Message}"); }
    }
}