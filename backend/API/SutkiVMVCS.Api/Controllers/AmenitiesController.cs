using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SutkiVMVCS.DTOs.Amenities;
using SutkiVMVCS.Services.Shared;

namespace SutkiVMVCS.Controllers;

[Route("api/amenities")]
public class AmenitiesController : ApiControllerBase
{
    private readonly AmenityService _amenityService;

    public AmenitiesController(AmenityService amenityService) => _amenityService = amenityService;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<AmenityDto>>> GetAll(CancellationToken ct) =>
        Ok(await _amenityService.GetAllAsync(ct));

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<AmenityDto>> Create([FromBody] CreateAmenityDto dto, CancellationToken ct) =>
        FromActionResult(await _amenityService.CreateAsync(dto, ct));

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateAmenity(int id, [FromBody] CreateAmenityDto dto, CancellationToken ct) =>
        FromResult(await _amenityService.UpdateAsync(id, dto, ct));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        FromResult(await _amenityService.DeleteAsync(id, ct));

    [HttpPost("batch")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateBatch([FromBody] List<CreateAmenityDto> dtos, CancellationToken ct) =>
        FromResult(await _amenityService.CreateBatchAsync(dtos, ct));
}