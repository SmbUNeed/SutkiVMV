using Ical.Net;
using Ical.Net.CalendarComponents;
using Ical.Net.DataTypes;
using Ical.Net.Serialization;
using Microsoft.EntityFrameworkCore;
using SutkiVMVCS.Data;
using SutkiVMVCS.Data.Models;
using SutkiVMVCS.Domain.Enums;
using SutkiVMVCS.DTOs.Bookings;
using SutkiVMVCS.Services.Shared;

namespace SutkiVMVCS.Services.ICal;

public class ICalService
{
    private readonly AppDbContext _context;
    private readonly FcmService _fcm;
    private readonly IMaxService _max;

    public ICalService(AppDbContext context, FcmService fcm, IMaxService max)
    {
        _context = context;
        _fcm = fcm;
        _max = max;
    }

    public async Task<string> ExportAsync(int apartmentId, CancellationToken ct = default)
    {
        var apt = await _context.Apartments
            .Include(a => a.Bookings)
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == apartmentId, ct);

        if (apt == null) return "";

        var calendar = new Calendar();

        foreach (var b in apt.Bookings.Where(b => b.Status == BookingStatus.Confirmed))
        {
            calendar.Events.Add(new CalendarEvent
            {
                Uid = $"booking-{b.Id}@sutkivmv.ru",
                Summary = "Занято",
                Start = new CalDateTime(b.StartDate, "UTC"),
                End = new CalDateTime(b.EndDate, "UTC"),
            });
        }

        return new CalendarSerializer().SerializeToString(calendar) ?? "";
    }

    public async Task<List<ExternalCalendar>> GetExternalAsync(int apartmentId, CancellationToken ct = default) =>
        await _context.ExternalCalendars
            .Where(c => c.ApartmentId == apartmentId)
            .AsNoTracking()
            .ToListAsync(ct);

    public async Task<ServiceResult<ExternalCalendar>> AddExternalAsync(
        int apartmentId,
        AddExternalCalendarDto dto,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dto.ICalUrl))
            return ServiceResult<ExternalCalendar>.Fail("Ссылка на iCal не может быть пустой", 400);

        var apartmentExists = await _context.Apartments
            .AnyAsync(a => a.Id == apartmentId && !a.IsDeleted, ct);
        if (!apartmentExists)
            return ServiceResult<ExternalCalendar>.Fail("Квартира не найдена", 404);

        var cal = new ExternalCalendar
        {
            ApartmentId = apartmentId,
            Name = dto.Name?.Trim() ?? "",
            ICalUrl = dto.ICalUrl.Trim()
        };

        _context.ExternalCalendars.Add(cal);
        await _context.SaveChangesAsync(ct);

        return ServiceResult<ExternalCalendar>.Ok(cal, 201);
    }

    public async Task<ServiceResult<object>> DeleteExternalAsync(int id, CancellationToken ct = default)
    {
        var cal = await _context.ExternalCalendars.FindAsync([id], ct);
        if (cal == null)
            return ServiceResult<object>.Fail("Внешний календарь не найден", 404);

        _context.ExternalCalendars.Remove(cal);
        await _context.SaveChangesAsync(ct);

        return ServiceResult<object>.Ok(new { }, 204);
    }

    public async Task<int> SyncAsync(int apartmentId, CancellationToken ct = default)
    {
        var cals = await _context.ExternalCalendars
            .Where(c => c.ApartmentId == apartmentId)
            .ToListAsync(ct);

        foreach (var cal in cals)
            await ImportAsync(cal, ct);

        return cals.Count;
    }

    public async Task ImportAsync(ExternalCalendar extCal, CancellationToken ct = default)
    {
        using var http = new HttpClient();
        string icsContent;
        try { icsContent = await http.GetStringAsync(extCal.ICalUrl, ct); }
        catch { return; }

        var calendar = Calendar.Load(icsContent);
        if (calendar == null) return;

        var newBookings = new List<string>();
        var changedBookings = new List<string>();

        var local = await _context.Bookings
            .Where(b => b.ApartmentId == extCal.ApartmentId && b.Status == BookingStatus.Confirmed)
            .Select(b => new { b.StartDate, b.EndDate })
            .ToListAsync(ct);

        var keepUids = new HashSet<string>();

        foreach (var ev in calendar.Events)
        {
            if (string.IsNullOrWhiteSpace(ev.Uid) || ev.Uid.EndsWith("@sutkivmv.ru", StringComparison.OrdinalIgnoreCase))
                continue;
            if (ev.DtStart == null || ev.DtEnd == null) continue;

            var uid = ev.Uid;
            var newStart = ev.DtStart.AsUtc;
            var newEnd = ev.DtEnd.AsUtc;

            keepUids.Add(uid);
            if (local.Any(b => b.StartDate.Date == newStart.Date && b.EndDate.Date == newEnd.Date)) continue;

            var existing = await _context.ExternalBookings
                .FirstOrDefaultAsync(e => e.ExternalId == uid, ct);

            if (existing == null)
            {
                _context.ExternalBookings.Add(new ExternalBooking
                {
                    ApartmentId = extCal.ApartmentId,
                    ExternalId = uid,
                    Source = extCal.Name,
                    StartDate = newStart,
                    EndDate = newEnd,
                });
                newBookings.Add($"{extCal.Name}: {newStart:dd.MM} — {newEnd:dd.MM}");
            }
            else if (existing.StartDate != newStart || existing.EndDate != newEnd)
            {
                var oldStart = existing.StartDate;
                var oldEnd = existing.EndDate;
                existing.StartDate = newStart;
                existing.EndDate = newEnd;
                changedBookings.Add(
                    $"{extCal.Name}: {oldStart:dd.MM}–{oldEnd:dd.MM} → {newStart:dd.MM}–{newEnd:dd.MM}");
            }
        }

        var toDelete = await _context.ExternalBookings
            .Where(e => e.ApartmentId == extCal.ApartmentId
                && e.Source == extCal.Name
                && !keepUids.Contains(e.ExternalId))
            .ToListAsync(ct);
        _context.ExternalBookings.RemoveRange(toDelete);

        extCal.LastSync = DateTime.UtcNow;
        await _context.SaveChangesAsync(ct);

        var apt = await _context.Apartments.FindAsync([extCal.ApartmentId], ct);
        var aptName = apt?.Title ?? $"Квартира #{extCal.ApartmentId}";
        var tokens = await _context.DeviceTokens.Select(t => t.Token).ToListAsync(ct);

        foreach (var info in newBookings)
        {
            var msg = $"🔔 Новая бронь ({info})\n🏠 {aptName}";
            try { await _max.SendNotificationAsync(msg); } catch { }

            foreach (var token in tokens)
            {
                bool isSuccess = await _fcm.SendAsync(token, "Новая внешняя бронь", $"{aptName}: {info}");
                if (!isSuccess)
                    await _context.DeviceTokens.Where(dt => dt.Token == token).ExecuteDeleteAsync(ct);
            }
        }

        foreach (var info in changedBookings)
        {
            var msg = $"✏️ Изменение брони ({info})\n🏠 {aptName}";
            try { await _max.SendNotificationAsync(msg); } catch { }

            foreach (var token in tokens)
            {
                bool isSuccess = await _fcm.SendAsync(token, "Изменение брони", $"{aptName}: {info}");
                if (!isSuccess)
                    await _context.DeviceTokens.Where(dt => dt.Token == token).ExecuteDeleteAsync(ct);
            }
        }
    }
}