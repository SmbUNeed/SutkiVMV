using Microsoft.EntityFrameworkCore;
using SutkiVMVCS.Data;
using SutkiVMVCS.Data.Models;
using SutkiVMVCS.Domain.Enums;
using SutkiVMVCS.DTOs.Apartments;
using SutkiVMVCS.DTOs.WikiPlaces;
using SutkiVMVCS.Mappers;

namespace SutkiVMVCS.Services.Shared;

public class WikiPlaceService
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];

    private readonly AppDbContext _context;
    private readonly string _uploadRoot;

    public WikiPlaceService(AppDbContext context, UploadSettings upload)
    {
        _context = context;
        _uploadRoot = upload.WikiUploadPath;
    }

    public async Task<List<WikiPlaceDto>> GetAllAsync(CancellationToken ct)
    {
        var places = await _context.WikiPlaces
            .AsNoTracking()
            .ToListAsync(ct);

        return places.Select(p => p.ToDto()).ToList();
    }

    public async Task<ServiceResult<WikiPlaceDto>> GetByIdAsync(int id, CancellationToken ct)
    {
        var place = await _context.WikiPlaces
            .Include(w => w.NearbyPlace)
            .AsNoTracking()
            .FirstOrDefaultAsync(w => w.Id == id, ct);

        if (place == null)
            return ServiceResult<WikiPlaceDto>.Fail("Место не найдено", 404);

        var dto = place.ToDto();

        if (place.NearbyPlace != null)
        {
            dto.NearbyApartments = await _context.Set<ApartmentNearbyPlace>()
                .Where(an => an.NearbyPlaceId == place.NearbyPlace.Id
                          && an.Apartment.IsActive
                          && !an.Apartment.IsDeleted)
                .Include(an => an.Apartment)
                    .ThenInclude(a => a.ApartmentGallery)
                .AsNoTracking()
                .Select(an => new ApartmentDto
                {
                    Id = an.Apartment.Id,
                    Title = an.Apartment.Title,
                    PricePerNight = an.Apartment.PricePerNight,
                    MainImage = an.Apartment.ApartmentGallery
                                       .Where(g => g.IsMain)
                                       .Select(g => g.ImagePath)
                                       .FirstOrDefault()
                                  ?? an.Apartment.ApartmentGallery
                                       .Select(g => g.ImagePath)
                                       .FirstOrDefault()
                })
                .ToListAsync(ct);
        }

        return ServiceResult<WikiPlaceDto>.Ok(dto);
    }

    public async Task<WikiPlaceDto> CreateAsync(CreateWikiPlaceDto dto, CancellationToken ct)
    {
        var wikiPlace = new WikiPlace
        {
            Name = dto.Name,
            Description = dto.Description,
            PhotoPath = dto.PhotoPath,
            Type = Enum.TryParse<WikiPlaceType>(dto.Type, true, out var t) ? t : WikiPlaceType.Other,
            NearbyPlaceId = dto.NearbyPlaceId
        };

        _context.WikiPlaces.Add(wikiPlace);
        await _context.SaveChangesAsync(ct);

        if (dto.NearbyPlaceId.HasValue)
        {
            var nearby = await _context.NearbyPlaces.FindAsync([dto.NearbyPlaceId.Value], ct);
            if (nearby != null)
            {
                nearby.WikiPlaceId = wikiPlace.Id;
                await _context.SaveChangesAsync(ct);
            }
        }

        return wikiPlace.ToDto();
    }

    public async Task<ServiceResult<object>> UpdateAsync(int id, UpdateWikiPlaceDto dto, CancellationToken ct)
    {
        var place = await _context.WikiPlaces.FindAsync([id], ct);
        if (place == null)
            return ServiceResult<object>.Fail("Место не найдено", 404);

        place.Name = dto.Name;
        place.Description = dto.Description;
        place.Type = Enum.TryParse<WikiPlaceType>(dto.Type, true, out var t) ? t : WikiPlaceType.Other;

        var oldNearby = await _context.NearbyPlaces
            .FirstOrDefaultAsync(n => n.WikiPlaceId == id, ct);
        if (oldNearby != null)
            oldNearby.WikiPlaceId = null;

        place.NearbyPlaceId = dto.NearbyPlaceId;
        await _context.SaveChangesAsync(ct);

        if (dto.NearbyPlaceId.HasValue)
        {
            var nearby = await _context.NearbyPlaces.FindAsync([dto.NearbyPlaceId.Value], ct);
            if (nearby != null)
            {
                nearby.WikiPlaceId = place.Id;
                await _context.SaveChangesAsync(ct);
            }
        }

        return ServiceResult<object>.Ok(new { }, 204);
    }

    public async Task<ServiceResult<object>> DeleteAsync(int id, CancellationToken ct)
    {
        var place = await _context.WikiPlaces.FindAsync([id], ct);
        if (place == null)
            return ServiceResult<object>.Fail("Место не найдено", 404);

        var oldPath = place.PhotoPath;
        _context.WikiPlaces.Remove(place);
        await _context.SaveChangesAsync(ct);

        TryDeleteFile(oldPath);
        return ServiceResult<object>.Ok(new { }, 204);
    }

    public async Task<ServiceResult<object>> UploadPhotoAsync(int id, IFormFile? file, CancellationToken ct)
    {
        var place = await _context.WikiPlaces.FindAsync([id], ct);
        if (place == null)
            return ServiceResult<object>.Fail("Место не найдено", 404);

        if (file == null || file.Length == 0)
            return ServiceResult<object>.Fail("Файл не передан", 400);

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
            return ServiceResult<object>.Fail("Недопустимый формат файла", 400);

        if (!string.IsNullOrEmpty(place.PhotoPath))
            TryDeleteFile(place.PhotoPath);

        var dir = Path.Combine(_uploadRoot, id.ToString());
        Directory.CreateDirectory(dir);

        await using var stream = file.OpenReadStream();
        var fileName = await ImageHelper.SaveAsWebp(stream, dir);

        place.PhotoPath = $"/wiki_places/{id}/{fileName}";
        await _context.SaveChangesAsync(ct);

        return ServiceResult<object>.Ok(new { photoPath = place.PhotoPath });
    }

    public async Task<ServiceResult<object>> DeletePhotoAsync(int id, CancellationToken ct)
    {
        var place = await _context.WikiPlaces.FindAsync([id], ct);
        if (place == null)
            return ServiceResult<object>.Fail("Место не найдено", 404);

        if (string.IsNullOrEmpty(place.PhotoPath))
            return ServiceResult<object>.Ok(new { }, 204);

        var oldPath = place.PhotoPath;
        place.PhotoPath = "";
        await _context.SaveChangesAsync(ct);

        TryDeleteFile(oldPath);
        return ServiceResult<object>.Ok(new { }, 204);
    }

    private void TryDeleteFile(string? photoPath)
    {
        const string prefix = "/wiki_places/";
        if (string.IsNullOrEmpty(photoPath) || !photoPath.StartsWith(prefix, StringComparison.Ordinal))
            return;

        var root = Path.GetFullPath(_uploadRoot) + Path.DirectorySeparatorChar;
        var diskPath = Path.GetFullPath(Path.Combine(_uploadRoot, photoPath[prefix.Length..]));

        if (diskPath.StartsWith(root, StringComparison.Ordinal) && File.Exists(diskPath))
            File.Delete(diskPath);
    }
}