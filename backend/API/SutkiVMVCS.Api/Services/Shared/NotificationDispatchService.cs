using Microsoft.EntityFrameworkCore;
using SutkiVMVCS.Data;
using SutkiVMVCS.Data.Models;

namespace SutkiVMVCS.Services.Shared;

public class NotificationDispatchService
{
    private readonly AppDbContext _context;
    private readonly FcmService _fcm;
    private readonly IMaxService _maxBotService;

    public NotificationDispatchService(AppDbContext context, FcmService fcm, IMaxService maxBotService)
    {
        _context = context;
        _fcm = fcm;
        _maxBotService = maxBotService;
    }

    public async Task NotifyNewBookingAsync(
        Apartment apartment,
        string phoneNumber,
        DateTime startDate,
        DateTime endDate,
        int bookingId,
        CancellationToken ct
    )
    {
        try
        {
            await _maxBotService.SendBookingNotificationAsync(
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
}
