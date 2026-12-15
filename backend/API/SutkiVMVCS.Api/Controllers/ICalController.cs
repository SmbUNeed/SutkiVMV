using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SutkiVMVCS.Data.Models;
using SutkiVMVCS.DTOs.Bookings;
using SutkiVMVCS.Services.Shared;

namespace SutkiVMVCS.Controllers;

[Route("api/ical")]
public class ICalController : ApiControllerBase
{
    private readonly ICalService _icalService;

    public ICalController(ICalService icalService) => _icalService = icalService;

    [HttpGet("{apartmentId:int}/export")]
    public async Task<IActionResult> Export(int apartmentId, CancellationToken ct)
    {
        var ics = await _icalService.ExportAsync(apartmentId, ct);
        return Content(ics, "text/calendar");
    }

    [HttpGet("{apartmentId:int}/external")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IEnumerable<ExternalCalendar>>> GetExternal(int apartmentId, CancellationToken ct) =>
        Ok(await _icalService.GetExternalAsync(apartmentId, ct));

    [HttpPost("{apartmentId:int}/external")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ExternalCalendar>> AddExternal(
        int apartmentId,
        [FromBody] AddExternalCalendarDto dto,
        CancellationToken ct) =>
        FromActionResult(await _icalService.AddExternalAsync(apartmentId, dto, ct));

    [HttpDelete("external/{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteExternal(int id, CancellationToken ct) =>
        FromResult(await _icalService.DeleteExternalAsync(id, ct));

    [HttpPost("{apartmentId:int}/sync")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Sync(int apartmentId, CancellationToken ct) =>
        Ok(new { synced = await _icalService.SyncAsync(apartmentId, ct) });
}
