using Microsoft.EntityFrameworkCore;
using SutkiVMVCS.Data;
using SutkiVMVCS.Data.Models;
using SutkiVMVCS.Domain.Enums;
using SutkiVMVCS.DTOs.Bookings;
using SutkiVMVCS.DTOs.Payments;
using SutkiVMVCS.Mappers;
using SutkiVMVCS.Services.Messaging;
using SutkiVMVCS.Services.YooKassa;

namespace SutkiVMVCS.Services.Shared
{
    public class BookingService
    {
        private readonly AppDbContext _context;
        private readonly NotificationDispatchService _notifications;
        private readonly IYooKassaService _yooKassa;
        public BookingService(AppDbContext context, NotificationDispatchService notifications, IYooKassaService yooKassa)
        {
            _context = context;
            _notifications = notifications;
            _yooKassa = yooKassa;
        }

        public async Task<List<AdminBookingDto>> GetAllAsync(CancellationToken ct)
        {
            var bookings = await _context.Bookings
                .Include(b => b.Apartment)
                .Include(b => b.Client)
                .Include(b => b.Payments)
                .OrderByDescending(b => b.CreatedAt)
                .AsNoTracking()
                .ToListAsync(ct);

            return bookings.Select(b => b.ToAdminDto()).ToList();
        }

        public async Task<List<BookingDto>> GetByApartmentAsync(int apartmentId, CancellationToken ct)
        {
            return await _context.Bookings
                .Where(b => b.ApartmentId == apartmentId)
                .OrderBy(b => b.StartDate)
                .AsNoTracking()
                .Select(b => new BookingDto
                {
                    Id = b.Id,
                    StartDate = b.StartDate,
                    EndDate = b.EndDate,
                    Status = b.Status.ToString()
                })
                .ToListAsync(ct);
        }

        public async Task<List<AdminBookingDto>> GetByClientAsync(int clientId, CancellationToken ct)
        {
            var bookings = await _context.Bookings
                .Where(b => b.ClientId == clientId)
                .Include(b => b.Apartment)
                .Include(b => b.Client)
                .Include(b => b.Payments)
                .OrderByDescending(b => b.CreatedAt)
                .AsNoTracking()
                .ToListAsync(ct);

            return bookings.Select(b => b.ToAdminDto()).ToList();
        }

        public async Task<ServiceResult<AdminBookingDto>> CreateAdminAsync(CreateBookingDto dto, CancellationToken ct)
        {
            if (dto.StartDate >= dto.EndDate)
                return ServiceResult<AdminBookingDto>.Fail("Дата заезда должна быть раньше даты выезда", 400);

            var apartment = await _context.Apartments.FindAsync([dto.ApartmentId], ct);
            if (apartment == null || apartment.IsDeleted)
                return ServiceResult<AdminBookingDto>.Fail("Квартира не найдена", 404);

            var client = await _context.Clients.FindAsync([dto.ClientId], ct);
            if (client == null)
                return ServiceResult<AdminBookingDto>.Fail("Клиент не найден", 404);

            var (booking, error) = await CreateAsync(
                apartment, dto.ClientId, dto.Guests, dto.StartDate, dto.EndDate,
                BookingSource.AdminManual, ct, BookingStatus.Confirmed, price: dto.AdminPrice);

            if (booking == null)
                return ServiceResult<AdminBookingDto>.Fail(error ?? "Ошибка создания брони", 409);

            booking.Apartment ??= apartment;
            booking.Client ??= client;

            return ServiceResult<AdminBookingDto>.Ok(booking.ToAdminDto());
        }

        public async Task<List<BookingDetailDto>> GetMyBookingsAsync(int userId, CancellationToken ct)
        {
            var client = await _context.Clients
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.UserId == userId, ct);

            if (client == null)
                return [];

            var bookings = await _context.Bookings
                .Where(b => b.ClientId == client.Id)
                .Include(b => b.Apartment)
                    .ThenInclude(a => a.ApartmentGallery)
                .Include(b => b.Payments)
                .OrderByDescending(b => b.CreatedAt)
                .AsNoTracking()
                .ToListAsync(ct);

            return bookings.Select(b => b.ToBookingDetailDto()).ToList();
        }

        public async Task<ServiceResult<Booking>> CreateForUserAsync(int userId, UserCreateBookingDto dto, CancellationToken ct)
        {
            if (dto.StartDate >= dto.EndDate)
                return ServiceResult<Booking>.Fail("Дата заезда должна быть раньше даты выезда", 400);

            var client = await _context.Clients.FirstOrDefaultAsync(c => c.UserId == userId, ct);
            if (client == null || client.InBlackList)
                return ServiceResult<Booking>.Fail("Профиль клиента не найден. Обратитесь в поддержку.", 400);

            if ((dto.EndDate - dto.StartDate).Days > 10)
                return ServiceResult<Booking>.Fail("Бесплатное бронирование доступно на срок не более 10 суток. Пожалуйста, выберите оплату.", 400);

            bool hasRecentPendingBooking = await _context.Bookings.AnyAsync(b =>
                b.ClientId == client.Id &&
                b.Status == BookingStatus.Pending &&
                (DateTime.UtcNow - b.CreatedAt).TotalHours <= 24,
                ct);

            if (hasRecentPendingBooking)
                return ServiceResult<Booking>.Fail("Вы уже создавали заявку на бесплатное бронирование в последние 24 часа. Попробуйте позже или выберите оплату.", 400);

            var apartment = await _context.Apartments.FindAsync([dto.ApartmentId], ct);
            if (apartment == null || !apartment.IsActive || apartment.IsDeleted)
                return ServiceResult<Booking>.Fail("Квартира не найдена или недоступна", 404);

            var (booking, error) = await CreateAsync(
                apartment, client.Id, dto.Guests, dto.StartDate, dto.EndDate, BookingSource.SiteUser, ct);

            if (booking == null)
                return ServiceResult<Booking>.Fail(error ?? "Ошибка бронирования", 409);

            await _notifications.NotifyNewBookingAsync(apartment, client.PhoneNumber, dto.StartDate, dto.EndDate, booking.Id, ct);

            return ServiceResult<Booking>.Ok(booking);
        }

        public async Task<(Booking? Booking, string? Error)> CreateAsync(
            Apartment apartment,
            int clientId,
            int guests,
            DateTime start,
            DateTime end,
            BookingSource source,
            CancellationToken ct,
            BookingStatus status = BookingStatus.Pending,
            decimal? price = null)
        {
            var s = start.ToUniversalTime();
            var e = end.ToUniversalTime();

            bool busy =
                await _context.Bookings.AnyAsync(b =>
                    b.ApartmentId == apartment.Id && b.Status != BookingStatus.Canceled &&
                    b.StartDate < e && b.EndDate > s, ct) ||
                await _context.ExternalBookings.AnyAsync(x =>
                    x.ApartmentId == apartment.Id && x.StartDate < e && x.EndDate > s, ct);

            if (busy) return (null, "Квартира занята в выбранные даты");

            var rules = await _context.PriceRules.ToListAsync(ct);

            Booking? before = null, after = null;
            if (price == null)
            {
                before = await _context.Bookings.FirstOrDefaultAsync(b =>
                    b.ApartmentId == apartment.Id && b.ClientId == clientId &&
                    b.Guests == guests && b.Status == status &&
                    b.EndDate == s, ct);

                after = await _context.Bookings.FirstOrDefaultAsync(b =>
                    b.ApartmentId == apartment.Id && b.ClientId == clientId &&
                    b.Guests == guests && b.Status == status &&
                    b.StartDate == e, ct);
            }

            if (before != null || after != null)
            {
                var target = before ?? after!;
                var mergedStart = before?.StartDate ?? s;
                var mergedEnd = after?.EndDate ?? e;

                // ── МИГРАЦИЯ ПЛАТЕЖЕЙ ──
                // Если удаляем after, переносим все его платежи на target (before)
                if (before != null && after != null)
                {
                    // ЗАМЕНИ 'Payment' НА РЕАЛЬНОЕ ИМЯ ТВОЕЙ МОДЕЛИ ПЛАТЕЖЕЙ (например, Transaction или BookingPayment)
                    var paymentsToMove = await _context.Payments
                        .Where(p => p.BookingId == after.Id)
                        .ToListAsync(ct);

                    foreach (var payment in paymentsToMove)
                    {
                        payment.BookingId = target.Id;
                    }

                    _context.Bookings.Remove(after);
                }

                // Обновляем параметры целевой брони
                target.StartDate = mergedStart;
                target.EndDate = mergedEnd;
                target.TotalPrice = PricingService.CalculateTotal(mergedStart, mergedEnd, guests, apartment, rules);

                // Статус НЕ меняем, как и требовалось. 
                // Теперь у target будет 2 записи о платежах (если предоплаты были у обеих броней).

                await _context.SaveChangesAsync(ct);
                return (target, null);
            }

            var basePrice = PricingService.CalculateTotal(s, e, guests, apartment, rules);
            var total = price ?? basePrice;
            var discount = basePrice - total;

            if (total < 0 || total > basePrice)
                return (null, "Некорректная цена");

            var booking = new Booking
            {
                ApartmentId = apartment.Id,
                ClientId = clientId,
                Guests = guests,
                StartDate = s,
                EndDate = e,
                Status = status,
                Source = source,
                CreatedAt = DateTime.UtcNow,
                BasePrice = basePrice,
                TotalPrice = total,
                DiscountAmount = discount,
                PrepaymentAmount = PricingService.CalculatePrepayment(s, guests, apartment, rules, basePrice, total),
            };

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync(ct);
            return (booking, null);
        }

        public async Task<ServiceResult<object>> ChangeStatusAsync(int id, string rawStatus, CancellationToken ct)
        {
            var booking = await _context.Bookings.FindAsync([id], ct);
            if (booking == null)
                return ServiceResult<object>.Fail("Бронирование не найдено", 404);

            if (!Enum.TryParse<BookingStatus>(rawStatus, ignoreCase: true, out var parsed) ||
                parsed is not (BookingStatus.Pending or BookingStatus.Confirmed or BookingStatus.Canceled))
            {
                return ServiceResult<object>.Fail("Недопустимый статус. Допустимы: Pending, Confirmed, Canceled", 400);
            }

            booking.Status = parsed;
            await _context.SaveChangesAsync(ct);
            return ServiceResult<object>.Ok(new { }, 204);
        }

        public async Task<ServiceResult<object>> CancelAsync(int id, CancellationToken ct)
        {
            var booking = await _context.Bookings.FindAsync([id], ct);
            if (booking == null)
                return ServiceResult<object>.Fail("Бронирование не найдено", 404);

            if (booking.Status == BookingStatus.Canceled)
                return ServiceResult<object>.Fail("Бронирование уже отменено", 400);

            booking.Status = BookingStatus.Canceled;
            await _context.SaveChangesAsync(ct);
            return ServiceResult<object>.Ok(new { }, 204);
        }

        public async Task<ServiceResult<object>> ConfirmAsync(int id, CancellationToken ct)
        {
            var booking = await _context.Bookings.FindAsync([id], ct);
            if (booking == null)
                return ServiceResult<object>.Fail("Бронирование не найдено", 404);

            if (booking.Status == BookingStatus.Confirmed)
                return ServiceResult<object>.Fail("Бронирование уже подтверждено", 400);

            booking.Status = BookingStatus.Confirmed;
            await _context.SaveChangesAsync(ct);
            return ServiceResult<object>.Ok(new { }, 204);
        }

        public async Task<ServiceResult<object>> UpdateAsync(int id, CreateBookingDto dto, CancellationToken ct)
        {
            var booking = await _context.Bookings.FindAsync([id], ct);
            if (booking == null)
                return ServiceResult<object>.Fail("Бронирование не найдено", 404);

            var apartment = await _context.Apartments.FindAsync([dto.ApartmentId], ct);
            if (apartment == null)
                return ServiceResult<object>.Fail("Квартира не найдена", 400);

            if (dto.StartDate >= dto.EndDate)
                return ServiceResult<object>.Fail("Дата заезда должна быть раньше даты выезда", 400);

            var s = dto.StartDate.ToUniversalTime();
            var e = dto.EndDate.ToUniversalTime();

            bool busy =
                await _context.Bookings.AnyAsync(b =>
                    b.Id != id && b.ApartmentId == dto.ApartmentId && b.Status != BookingStatus.Canceled &&
                    b.StartDate < e && b.EndDate > s, ct) ||
                await _context.ExternalBookings.AnyAsync(x =>
                    x.ApartmentId == dto.ApartmentId && x.StartDate < e && x.EndDate > s, ct);

            if (busy)
                return ServiceResult<object>.Fail("Квартира занята в выбранные даты", 409);

            var rules = await _context.PriceRules.ToListAsync(ct);
            var basePrice = PricingService.CalculateTotal(s, e, dto.Guests, apartment, rules);
            var total = dto.AdminPrice ?? (booking.DiscountAmount > 0 ? Math.Max(basePrice - booking.DiscountAmount, 0) : basePrice);

            if (total < 0 || total > basePrice)
                return ServiceResult<object>.Fail("Некорректная цена", 400);

            if (booking.PaidAmount > 0 && total != booking.TotalPrice)
                return ServiceResult<object>.Fail("Бронь уже оплачена", 400);

            booking.ApartmentId = dto.ApartmentId;
            booking.ClientId = dto.ClientId;
            booking.StartDate = s;
            booking.EndDate = e;
            booking.Guests = dto.Guests;
            booking.BasePrice = basePrice;
            booking.TotalPrice = total;
            booking.DiscountAmount = basePrice - total;
            booking.PrepaymentAmount = PricingService.CalculatePrepayment(s, dto.Guests, apartment, rules, basePrice, total);

            if (booking.DiscountAmount > 0 && booking.Status == BookingStatus.Pending)
                booking.Status = BookingStatus.AwaitingPayment;

            await _context.SaveChangesAsync(ct);
            return ServiceResult<object>.Ok(new { }, 204);
        }

        public async Task<ServiceResult<object>> DeleteAsync(int id, CancellationToken ct)
        {
            var booking = await _context.Bookings.FindAsync([id], ct);
            if (booking == null)
                return ServiceResult<object>.Fail("Бронирование не найдено", 404);

            _context.Bookings.Remove(booking);
            await _context.SaveChangesAsync(ct);
            return ServiceResult<object>.Ok(new { }, 204);
        }

        public async Task<ServiceResult<object>> GetPublicBookingAsync(int id, string token, CancellationToken ct)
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
                return ServiceResult<object>.Fail("Бронирование не найдено или ссылка недействительна", 404);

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

            return ServiceResult<object>.Ok(result);
        }

        public async Task<ServiceResult<object>> PayPublicAsync(int id, string token, PayPublicRequest dto, CancellationToken ct)
        {
            var booking = await _context.Bookings
                .Include(b => b.Apartment)
                .Include(b => b.Payments)
                .Include(b => b.Client)
                .FirstOrDefaultAsync(b => b.Id == id, ct);

            if (booking == null || booking.PublicToken != token)
                return ServiceResult<object>.Fail("Бронирование не найдено или ссылка недействительна", 404);

            var reason = GetPayBlockReason(booking);
            if (reason != null)
                return ServiceResult<object>.Fail(reason, 400);

            if (HasActivePendingPayment(booking))
                return ServiceResult<object>.Fail("Платёж уже создан. Завершите его или подождите немного.", 409);

            if (string.IsNullOrWhiteSpace(booking.Client?.Email) &&
                string.IsNullOrWhiteSpace(booking.Client?.PhoneNumber))
                return ServiceResult<object>.Fail("Не указаны контакты для чека. Обратитесь в поддержку.", 400);

            decimal remaining = booking.RemainingAmount;
            decimal amountToCharge;
            PaymentType paymentType;

            if (booking.PaidAmount > 0)
            {
                paymentType = PaymentType.Balance;
                amountToCharge = remaining;
            }
            else if (dto.PayInFull || booking.PrepaymentAmount <= 0 || booking.PrepaymentAmount >= remaining)
            {
                paymentType = PaymentType.Full;
                amountToCharge = remaining;
            }
            else
            {
                paymentType = PaymentType.Prepayment;
                amountToCharge = booking.PrepaymentAmount;
            }

            var paymentResult = await _yooKassa.CreatePaymentAsync(
                booking,
                $"Бронь #{booking.Id} — {booking.Apartment.Title}",
                amountToCharge,
                booking.Client!.PhoneNumber,
                booking.Client.Email,
                ct);

            if (!paymentResult.Success || paymentResult.PaymentId == null)
                return ServiceResult<object>.Fail(paymentResult.Error ?? "Ошибка создания платежа", 400);

            _context.Payments.Add(new Payment
            {
                BookingId = booking.Id,
                PaymentId = paymentResult.PaymentId,
                Paid = amountToCharge,
                Status = PaymentStatus.Pending,
                Type = paymentType,
                CreatedAt = DateTime.UtcNow
            });
            await _context.SaveChangesAsync(ct);

            return ServiceResult<object>.Ok(new
            {
                url = paymentResult.ConfirmationUrl,
                paymentId = paymentResult.PaymentId,
                amount = amountToCharge
            });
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
    }
}
