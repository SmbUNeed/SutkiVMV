using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SutkiVMVCS.Data.Models;
using SutkiVMVCS.DTOs.Apartments;
using SutkiVMVCS.DTOs.Common;
using SutkiVMVCS.DTOs.Nearby;
using SutkiVMVCS.DTOs.Rules;
using SutkiVMVCS.Services.Shared;

namespace SutkiVMVCS.Controllers;

public class ApartmentsController : ApiControllerBase
{
    private readonly ApartmentService _apartmentService;

    public ApartmentsController(ApartmentService apartmentService) => _apartmentService = apartmentService;

    // ── Квартиры ──────────────────────────────────────────────────────────

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApartmentDetailDto>> GetById(int id, CancellationToken ct) =>
        FromActionResult(await _apartmentService.GetByIdAsync(id, ct));

    [HttpGet("admin/{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApartmentDto>> GetByIdAdmin(int id, CancellationToken ct) =>
        FromActionResult(await _apartmentService.GetByIdAdminAsync(id, ct));

    [HttpGet("all")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IEnumerable<ApartmentDto>>> GetAll(CancellationToken ct) =>
        Ok(await _apartmentService.GetAllAsync(ct));

    [HttpGet("admin-summary")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IEnumerable<AdminApartmentSummaryDto>>> GetAdminSummary(CancellationToken ct) =>
        Ok(await _apartmentService.GetAdminSummaryAsync(ct));

    [HttpGet("short")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IEnumerable<ApartmentShortDto>>> GetShort(CancellationToken ct) =>
        Ok(await _apartmentService.GetShortAsync(ct));

    [HttpGet("detailed")]
    public async Task<ActionResult<IEnumerable<ApartmentDto>>> GetDetailed(CancellationToken ct) =>
        Ok(await _apartmentService.GetDetailedAsync(ct));

    [HttpGet("summary")]
    public async Task<ActionResult<IEnumerable<ApartmentSummaryDto>>> GetSummary(CancellationToken ct) =>
        Ok(await _apartmentService.GetSummaryAsync(ct));

    [HttpGet("filter")]
    public async Task<ActionResult<IEnumerable<ApartmentDto>>> Filter(
        [FromQuery] decimal? minPrice, [FromQuery] decimal? maxPrice, [FromQuery] int? rooms, CancellationToken ct) =>
        Ok(await _apartmentService.FilterAsync(minPrice, maxPrice, rooms, ct));

    [HttpPost("new")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApartmentDto>> Create([FromBody] CreateApartmentDto dto, CancellationToken ct) =>
        Ok(await _apartmentService.CreateAsync(dto, ct));

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, [FromBody] Apartment updated, CancellationToken ct) =>
        FromResult(await _apartmentService.UpdateAsync(id, updated, ct));

    [HttpPost("{id:int}/amenities")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SetAmenities(int id, [FromBody] SetIdsDto dto, CancellationToken ct) =>
        FromResult(await _apartmentService.SetAmenitiesAsync(id, dto, ct));

    [HttpPost("{id:int}/rules")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SetRules(int id, [FromBody] SetIdsDto dto, CancellationToken ct) =>
        FromResult(await _apartmentService.SetRulesAsync(id, dto, ct));

    [HttpPost("{id:int}/nearby")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AddNearbyToApartment(int id, [FromBody] AddNearbyToApartmentDto dto, CancellationToken ct) =>
        FromResult(await _apartmentService.AddNearbyToApartmentAsync(id, dto, ct));

    [HttpDelete("{id:int}/rules/{ruleId:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> RemoveRule(int id, int ruleId, CancellationToken ct) =>
        FromResult(await _apartmentService.RemoveRuleAsync(id, ruleId, ct));

    [HttpDelete("{id:int}/nearby/{nearbyPlaceId:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> RemoveNearby(int id, int nearbyPlaceId, CancellationToken ct) =>
        FromResult(await _apartmentService.RemoveNearbyAsync(id, nearbyPlaceId, ct));

    [HttpPatch("restore/{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Restore(int id, CancellationToken ct) =>
        FromResult(await _apartmentService.RestoreAsync(id, ct));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        FromResult(await _apartmentService.DeleteAsync(id, ct));

    [HttpPost("{id}/set-active-{isActive:bool}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ChangeActivity(int id, bool isActive, CancellationToken ct) =>
        FromResult(await _apartmentService.ChangeActivityAsync(id, isActive, ct));

    // ── Глобальные правила ────────────────────────────────────────────────

    [HttpGet("rules")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IEnumerable<RuleDto>>> GetAllRules(CancellationToken ct) =>
        Ok(await _apartmentService.GetAllRulesAsync(ct));

    [HttpPost("rules")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<RuleDto>> CreateRule([FromBody] CreateRuleDto dto, CancellationToken ct) =>
        Ok(await _apartmentService.CreateRuleAsync(dto, ct));

    [HttpDelete("rules/{ruleId:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteRule(int ruleId, CancellationToken ct) =>
        FromResult(await _apartmentService.DeleteRuleAsync(ruleId, ct));

    [HttpPut("rules/{ruleId:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateRule(int ruleId, [FromBody] CreateRuleDto dto, CancellationToken ct) =>
        FromResult(await _apartmentService.UpdateRuleAsync(ruleId, dto, ct));

    // ── Глобальные места рядом ────────────────────────────────────────────

    [HttpGet("nearby-places")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IEnumerable<NearbyPlaceDto>>> GetAllNearbyPlaces(CancellationToken ct) =>
        Ok(await _apartmentService.GetAllNearbyPlacesAsync(ct));

    [HttpPost("nearby-places")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<NearbyPlaceDto>> CreateNearbyPlace([FromBody] CreateNearbyDto dto, CancellationToken ct) =>
        Ok(await _apartmentService.CreateNearbyPlaceAsync(dto, ct));

    [HttpDelete("nearby-places/{nearbyId:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteNearbyPlace(int nearbyId, CancellationToken ct) =>
        FromResult(await _apartmentService.DeleteNearbyPlaceAsync(nearbyId, ct));

    [HttpPut("nearby-places/{nearbyId:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateNearbyPlace(int nearbyId, [FromBody] CreateNearbyDto dto, CancellationToken ct) =>
        FromResult(await _apartmentService.UpdateNearbyPlaceAsync(nearbyId, dto, ct));
}