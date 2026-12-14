using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SutkiVMVCS.Data;
using SutkiVMVCS.Data.Models;
using SutkiVMVCS.DTOs.Amenities;

namespace SutkiVMVCS.Controllers;

[ApiController]
[Route("api/amenities")]
public class AmenitiesController : ControllerBase
{
    private readonly AppDbContext _context;
    public AmenitiesController(AppDbContext context) => _context = context;

    // GET /api/amenities — публичный (нужен фронту для отображения)
    [HttpGet]
    public async Task<ActionResult<IEnumerable<AmenityDto>>> GetAll()
    {
        var list = await _context.Amenities.AsNoTracking().ToListAsync();
        return Ok(list.Select(a => new AmenityDto { Id = a.Id, Name = a.Name, Icon = a.Icon }));
    }

    // POST /api/amenities
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<AmenityDto>> Create(CreateAmenityDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest(new { message = "Название удобства не может быть пустым" });

        var amenity = new Amenity { Name = dto.Name.Trim(), Icon = dto.Icon.Trim() };
        _context.Amenities.Add(amenity);
        await _context.SaveChangesAsync(ct);
        return Ok(new AmenityDto { Id = amenity.Id, Name = amenity.Name, Icon = amenity.Icon });
    }

    // DELETE /api/amenities/{id}
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Delete(int id, CancellationToken ct)
    {
        var amenity = await _context.Amenities.FindAsync(id, ct);
        if (amenity == null) return NotFound();
        _context.Amenities.Remove(amenity);
        await _context.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("batch")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> CreateBatch([FromBody] List<CreateAmenityDto> dtos, CancellationToken ct)
    {
        foreach (var dto in dtos)
        {
            if (!await _context.Amenities.AnyAsync(a => a.Name == dto.Name, ct))
            {
                _context.Amenities.Add(new Amenity { Name = dto.Name, Icon = dto.Icon });
            }
        }
        await _context.SaveChangesAsync(ct);
        return Ok();
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> UpdateAmenity(int id, CreateAmenityDto dto, CancellationToken ct)
    {
        var amenity = await _context.Amenities.FindAsync(id, ct);
        if (amenity == null) return NotFound();
        amenity.Name = dto.Name;
        amenity.Icon = dto.Icon;
        await _context.SaveChangesAsync(ct);
        return Ok();
    }
}