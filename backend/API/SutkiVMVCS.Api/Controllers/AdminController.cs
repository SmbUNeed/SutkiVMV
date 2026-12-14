using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SutkiVMVCS.Data.Models;
using SutkiVMVCS.DTOs.PriceRules;
using SutkiVMVCS.Services.Shared;

namespace SutkiVMVCS.Controllers;

[Authorize(Roles = "Admin")]
[Route("api/admin")]
public class AdminController : ApiControllerBase
{
    private readonly AdminService _adminService;

    public AdminController(AdminService adminService) => _adminService = adminService;

    [HttpGet("app/latest")]
    public async Task<IActionResult> GetLatestAppVersion(CancellationToken ct) =>
        FromResult(await _adminService.GetLatestAppVersionAsync(ct));

    [HttpGet("app/download/{versionCode:int}")]
    public async Task<IActionResult> DownloadApk(int versionCode, CancellationToken ct)
    {
        var result = await _adminService.OpenApkStreamAsync(versionCode, ct);
        if (!result.IsSuccess)
            return StatusCode(result.StatusCode, new { message = result.Error });

        var (stream, fileName) = result.Value;
        return File(stream, "application/vnd.android.package-archive", fileName, enableRangeProcessing: true);
    }

    [HttpPost("app/upload")]
    public async Task<IActionResult> UploadApk(
        [FromForm] int versionCode,
        [FromForm] string versionName,
        [FromForm] string releaseNotes,
        IFormFile? file,
        CancellationToken ct) =>
        FromResult(await _adminService.UploadApkAsync(versionCode, versionName, releaseNotes, file, ct));

    [HttpGet("price-rules")]
    public async Task<ActionResult<List<PriceRule>>> GetPriceRules(CancellationToken ct) =>
        Ok(await _adminService.GetPriceRulesAsync(ct));

    [HttpPost("price-rules")]
    public async Task<IActionResult> CreatePriceRule([FromBody] CreatePriceRuleDto dto, CancellationToken ct) =>
        FromResult(await _adminService.CreatePriceRuleAsync(dto, ct));

    [HttpPut("price-rules/{id:int}")]
    public async Task<IActionResult> UpdatePriceRule(int id, [FromBody] CreatePriceRuleDto dto, CancellationToken ct) =>
        FromResult(await _adminService.UpdatePriceRuleAsync(id, dto, ct));

    [HttpDelete("price-rules/{id:int}")]
    public async Task<IActionResult> DeletePriceRule(int id, CancellationToken ct) =>
        FromResult(await _adminService.DeletePriceRuleAsync(id, ct));

    [HttpGet("external-bookings")]
    public async Task<IActionResult> GetExternalBookings(CancellationToken ct) =>
        Ok(await _adminService.GetExternalBookingsAsync(ct));

    [HttpPut("external-bookings/{id:int}/client")]
    public async Task<IActionResult> PinClientToExternalBooking(int id, [FromQuery] int? clientId, CancellationToken ct) =>
        FromResult(await _adminService.PinClientToExternalBookingAsync(id, clientId, ct));
}