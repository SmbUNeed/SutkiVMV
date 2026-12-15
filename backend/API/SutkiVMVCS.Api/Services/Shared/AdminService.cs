using Microsoft.EntityFrameworkCore;
using SutkiVMVCS.Data;
using SutkiVMVCS.Data.Models;
using SutkiVMVCS.DTOs.PriceRules;
using SutkiVMVCS.Services.Messaging;

namespace SutkiVMVCS.Services.Shared;

public class AdminService
{
    private readonly AppDbContext _ctx;
    private readonly string _appUploadPath;
    private readonly NotificationDispatchService _notifications;
    private readonly FcmService _fcm;

    public AdminService(AppDbContext ctx, UploadSettings uploadSettings, FcmService fcm, NotificationDispatchService notifications)
    {
        _ctx = ctx;
        _appUploadPath = uploadSettings.AppUploadPath;
        _fcm = fcm;
        _notifications = notifications;
    }

    // ── Релизы приложения ────────────────────────────────────────────────

    public async Task<ServiceResult<object>> GetLatestAppVersionAsync(CancellationToken ct)
    {
        var latest = await _ctx.AppReleases
            .AsNoTracking()
            .OrderByDescending(r => r.VersionCode)
            .FirstOrDefaultAsync(ct);

        if (latest == null)
            return ServiceResult<object>.Fail("Релизы не найдены", 404);

        string downloadUrl = $"https://sutkivmv.ru/api/admin/app/download/{latest.VersionCode}";

        return ServiceResult<object>.Ok(new
        {
            latest.VersionCode,
            latest.VersionName,
            latest.ReleaseNotes,
            downloadUrl
        });
    }

    public async Task<ServiceResult<(Stream Stream, string FileName)>> OpenApkStreamAsync(int versionCode, CancellationToken ct)
    {
        var release = await _ctx.AppReleases
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.VersionCode == versionCode, ct);

        if (release == null)
            return ServiceResult<(Stream, string)>.Fail($"Релизов versionCode={versionCode} не найдено", 404);

        var filePath = Path.Combine(_appUploadPath, release.FileName);
        if (!File.Exists(filePath))
            return ServiceResult<(Stream, string)>.Fail("Файл не найден на сервере", 404);

        var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return ServiceResult<(Stream, string)>.Ok((fileStream, release.FileName));
    }

    public async Task<ServiceResult<string>> UploadApkAsync(
        int versionCode,
        string versionName,
        string releaseNotes,
        IFormFile? file,
        CancellationToken ct)
    {
        if (file == null || !file.FileName.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
            return ServiceResult<string>.Fail("Требуется файл .apk", 400);

        Directory.CreateDirectory(_appUploadPath);

        var uniqueFileName = $"app-{versionCode}-{Guid.NewGuid():N}.apk";
        var filePath = Path.Combine(_appUploadPath, uniqueFileName);

        await using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream, ct);
        }

        var release = new AppRelease
        {
            VersionCode = versionCode,
            VersionName = versionName,
            FileName = uniqueFileName,
            ReleaseNotes = releaseNotes,
        };

        _ctx.AppReleases.Add(release);
        await _ctx.SaveChangesAsync(ct);

        var tokens = await _ctx.DeviceTokens.Select(t => t.Token).ToListAsync(ct);

        foreach (var token in tokens)
        {
            bool isSuccess = await _fcm.SendAsync(token, "Доступна новая версия!", versionName);
            if (!isSuccess)
            {
                await _ctx.DeviceTokens.Where(d => d.Token == token).ExecuteDeleteAsync(ct);
            }
        }

        await _notifications.NotifyNewAppVersion(versionName, ct);

        return ServiceResult<string>.Ok("Приложение успешно загружено");
    }

    // ── Правила цен ──────────────────────────────────────────────────────

    public async Task<List<PriceRule>> GetPriceRulesAsync(CancellationToken ct) =>
        await _ctx.PriceRules.AsNoTracking().ToListAsync(ct);

    public async Task<ServiceResult<object>> CreatePriceRuleAsync(CreatePriceRuleDto dto, CancellationToken ct)
    {
        if (await _ctx.PriceRules.AnyAsync(pr => pr.StartDate == dto.StartDate, ct))
            return ServiceResult<object>.Fail("В правилах уже есть выбранная дата", 409);

        var priceRule = new PriceRule
        {
            ApartmentId = dto.ApartmentId,
            Label = dto.Label,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            IsRecurringYearly = dto.IsRecurringYearly,
            Multiplier = dto.Multiplier,
            FixedMarkup = dto.FixedMarkup
        };

        await _ctx.PriceRules.AddAsync(priceRule, ct);
        await _ctx.SaveChangesAsync(ct);

        return ServiceResult<object>.Ok(new { priceRule.Id }, 201);
    }

    public async Task<ServiceResult<object>> UpdatePriceRuleAsync(int id, CreatePriceRuleDto dto, CancellationToken ct)
    {
        var pr = await _ctx.PriceRules.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (pr == null)
            return ServiceResult<object>.Fail("Правило не найдено", 404);

        pr.ApartmentId = dto.ApartmentId;
        pr.Label = dto.Label;
        pr.StartDate = dto.StartDate;
        pr.EndDate = dto.EndDate;
        pr.IsRecurringYearly = dto.IsRecurringYearly;
        pr.Multiplier = dto.Multiplier;
        pr.FixedMarkup = dto.FixedMarkup;

        await _ctx.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { }, 204);
    }

    public async Task<ServiceResult<object>> DeletePriceRuleAsync(int id, CancellationToken ct)
    {
        var pr = await _ctx.PriceRules.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (pr == null)
            return ServiceResult<object>.Fail("Правило не найдено", 404);

        _ctx.PriceRules.Remove(pr);
        await _ctx.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { }, 204);
    }

    // ── Внешние бронирования ─────────────────────────────────────────────

    public async Task<List<object>> GetExternalBookingsAsync(CancellationToken ct)
    {
        return await _ctx.ExternalBookings
            .AsNoTracking()
            .Include(b => b.Apartment)
            .Select(b => (object)new
            {
                b.Id,
                b.ApartmentId,
                ApartmentTitle = b.Apartment.Title,
                b.ClientId,
                b.ClientName,
                b.Source,
                StartDate = b.StartDate.ToString("yyyy-MM-dd"),
                EndDate = b.EndDate.ToString("yyyy-MM-dd")
            })
            .ToListAsync(ct);
    }

    public async Task<ServiceResult<object>> PinClientToExternalBookingAsync(int id, int? clientId, CancellationToken ct)
    {
        var booking = await _ctx.ExternalBookings.FindAsync([id], ct);
        if (booking == null)
            return ServiceResult<object>.Fail("Бронирование не найдено", 404);

        booking.ClientId = clientId;
        await _ctx.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { }, 204);
    }
}
