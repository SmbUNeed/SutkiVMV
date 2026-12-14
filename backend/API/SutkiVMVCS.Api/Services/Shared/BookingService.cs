using Microsoft.EntityFrameworkCore;
using SutkiVMVCS.Data;
using SutkiVMVCS.Data.Models;
using SutkiVMVCS.Domain.Enums;
using SutkiVMVCS.DTOs.Bookings;
using SutkiVMVCS.Mappers;

namespace SutkiVMVCS.Services.Shared
{
    public class BookingService
    {
        private readonly AppDbContext _context;
        private readonly NotificationDispatchService _notifications;
        public BookingService(AppDbContext context, NotificationDispatchService notifications)
        {
            _context = context;
            _notifications = notifications;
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

        public async Task<ServiceResult<Booking>> CreateUserBookingAsync(int userId, UserCreateBookingDto dto, CancellationToken ct)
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
    }
}
