using Microsoft.EntityFrameworkCore;
using SutkiVMVCS.Data;
using SutkiVMVCS.Data.Models;
using SutkiVMVCS.Domain.Enums;
using SutkiVMVCS.Services.Shared;

namespace SutkiVMVCS.Services.Messaging;

public class NotificationDispatchService
{
    private readonly AppDbContext _context;
    private readonly FcmService _fcm;
    private readonly IMaxService _max;

    public NotificationDispatchService(AppDbContext context, FcmService fcm, IMaxService maxBotService)
    {
        _context = context;
        _fcm = fcm;
        _max = maxBotService;
    }

    public async Task NotifyNewBookingAsync(
        Apartment apartment,
        string phoneNumber,
        DateTime startDate,
        DateTime endDate,
        int bookingId,
        CancellationToken ct)
    {
        try
        {
            await _max.SendBookingNotificationAsync(
                $"🔔 Новое бронирование!\n" +
                $"🏠 Объект: {apartment.Title}\n" +
                $"📅 Даты: {startDate:dd.MM} - {endDate:dd.MM}\n" +
                $"Номер телефона: {phoneNumber}",
                bookingId);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MaxBot] SendBookingNotification error: {ex.Message}");
        }

        var data = new Dictionary<string, string>
        {
            ["bookingId"] = bookingId.ToString()
        };

        var tokens = await _context.DeviceTokens.Select(t => t.Token).ToListAsync(ct);

        foreach (var token in tokens)
        {
            bool isSuccess = await _fcm.SendAsync(
                token,
                "Новая бронь",
                $"{apartment.Title}: {startDate:dd.MM} — {endDate:dd.MM}",
                data);

            if (!isSuccess)
                await _context.DeviceTokens.Where(d => d.Token == token).ExecuteDeleteAsync(ct);
        }
    }

    public async Task NotifyPaymentSucceededAsync(Booking booking, PaymentType type, CancellationToken ct = default)
    {
        string payLabel = type switch
        {
            PaymentType.Prepayment => "Предоплата",
            PaymentType.Balance => "Доплата",
            PaymentType.Full => "Полная оплата",
            PaymentType.Refund => "Возврат",
            _ => "Операция"
        };

        var maxText =
            $"💳 {payLabel}\n🏠 {booking.Apartment?.Title}\n" +
            $"👤 {booking.Client?.FullName}  {booking.Client?.PhoneNumber}\n" +
            $"📅 {booking.StartDate:dd.MM.yyyy} — {booking.EndDate:dd.MM.yyyy}\n" +
            $"💰 {booking.TotalPrice:N0} ₽";

        try
        {
            await _max.SendBookingNotificationAsync(maxText, booking.Id);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Notifications] MAX error: {ex.Message}");
        }

        var data = new Dictionary<string, string>
        {
            ["bookingId"] = booking.Id.ToString()
        };

        var body = $"{booking.Apartment?.Title ?? ""}: {booking.StartDate:dd.MM} — {booking.EndDate:dd.MM}";
        await SendFcmToAllAsync(payLabel, body, data, ct);
    }

    public async Task NotifyExternalBookingChangeAsync(
        string title,
        string info,
        string apartmentTitle,
        CancellationToken ct = default)
    {
        var icon = title.Contains("Новая", StringComparison.OrdinalIgnoreCase) ? "🔔" : "✏️";
        var maxText = $"{icon} {title} ({info})\n🏠 {apartmentTitle}";

        try
        {
            await _max.SendNotificationAsync(maxText);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Notifications] MAX error: {ex.Message}");
        }

        await SendFcmToAllAsync(title, $"{apartmentTitle}: {info}", data: null, ct);
    }

    public async Task NotifyNewAppVersion(string versionName, CancellationToken ct = default)
    {
        await SendFcmToAllAsync("Доступна новая версия приложения!", versionName, data: null, ct);
    }

    public async Task NotifyNewReviewAsync(Review review, CancellationToken ct = default)
    {
        var data = new Dictionary<string, string>
        {
            ["reviewId"] = review.Id.ToString()
        };

        await SendFcmToAllAsync("Новый отзыв", $"{review.Client.AdminTag ?? review.Client.FullName} " +
            $"оставил(а) свой отзыв на {review.Apartment.AdminTag ?? review.Apartment.Title}!", data, ct);
    }

    private async Task SendFcmToAllAsync(
        string title,
        string body,
        Dictionary<string, string>? data,
        CancellationToken ct)
    {
        try
        {
            var tokens = await _context.DeviceTokens
                .Select(t => t.Token)
                .ToListAsync(ct);

            foreach (var token in tokens)
            {
                bool isSuccess = await _fcm.SendAsync(token, title, body, data);
                if (!isSuccess)
                {
                    await _context.DeviceTokens
                        .Where(dt => dt.Token == token)
                        .ExecuteDeleteAsync(ct);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Notifications] FCM error: {ex.Message}");
        }
    }
}
