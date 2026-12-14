using Microsoft.EntityFrameworkCore;
using SutkiVMVCS.Data;
using SutkiVMVCS.Data.Models;
using SutkiVMVCS.DTOs.Amenities;

namespace SutkiVMVCS.Services.Shared;

public class AmenityService
{
    private readonly AppDbContext _context;

    public AmenityService(AppDbContext context) => _context = context;

    public async Task<List<AmenityDto>> GetAllAsync(CancellationToken ct)
    {
        return await _context.Amenities
            .AsNoTracking()
            .Select(a => new AmenityDto { Id = a.Id, Name = a.Name, Icon = a.Icon })
            .ToListAsync(ct);
    }

    public async Task<ServiceResult<AmenityDto>> CreateAsync(CreateAmenityDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return ServiceResult<AmenityDto>.Fail("Название удобства не может быть пустым", 400);

        var amenity = new Amenity
        {
            Name = dto.Name.Trim(),
            Icon = dto.Icon?.Trim() ?? ""
        };

        _context.Amenities.Add(amenity);
        await _context.SaveChangesAsync(ct);

        return ServiceResult<AmenityDto>.Ok(
            new AmenityDto { Id = amenity.Id, Name = amenity.Name, Icon = amenity.Icon },
            201);
    }

    public async Task<ServiceResult<object>> UpdateAsync(int id, CreateAmenityDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return ServiceResult<object>.Fail("Название удобства не может быть пустым", 400);

        var amenity = await _context.Amenities.FindAsync([id], ct);
        if (amenity == null)
            return ServiceResult<object>.Fail("Удобство не найдено", 404);

        amenity.Name = dto.Name.Trim();
        amenity.Icon = dto.Icon?.Trim() ?? "";

        await _context.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { }, 204);
    }

    public async Task<ServiceResult<object>> DeleteAsync(int id, CancellationToken ct)
    {
        var amenity = await _context.Amenities.FindAsync([id], ct);
        if (amenity == null)
            return ServiceResult<object>.Fail("Удобство не найдено", 404);

        _context.Amenities.Remove(amenity);
        await _context.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { }, 204);
    }

    public async Task<ServiceResult<object>> CreateBatchAsync(IEnumerable<CreateAmenityDto> dtos, CancellationToken ct)
    {
        var validDtos = dtos
            .Where(d => !string.IsNullOrWhiteSpace(d.Name))
            .Select(d => new { Name = d.Name.Trim(), Icon = d.Icon?.Trim() ?? "" })
            .DistinctBy(d => d.Name)
            .ToList();

        if (validDtos.Count == 0)
            return ServiceResult<object>.Ok(new { added = 0 });

        var names = validDtos.Select(d => d.Name).ToList();
        var existingNames = await _context.Amenities
            .Where(a => names.Contains(a.Name))
            .Select(a => a.Name)
            .ToListAsync(ct);

        var existingSet = existingNames.ToHashSet();
        var toAdd = validDtos
            .Where(d => !existingSet.Contains(d.Name))
            .Select(d => new Amenity { Name = d.Name, Icon = d.Icon })
            .ToList();

        if (toAdd.Count > 0)
        {
            _context.Amenities.AddRange(toAdd);
            await _context.SaveChangesAsync(ct);
        }

        return ServiceResult<object>.Ok(new { added = toAdd.Count });
    }
}