using Microsoft.EntityFrameworkCore;
using SutkiVMVCS.Data;
using SutkiVMVCS.Data.Models;

namespace SutkiVMVCS.Services.Shared;

public class PhotoService
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];

    private readonly AppDbContext _context;
    private readonly string _uploadRoot;

    public PhotoService(AppDbContext context, UploadSettings upload)
    {
        _context = context;
        _uploadRoot = upload.ApartmentsUploadPath;
    }

    public async Task<ServiceResult<object>> UploadAsync(
        int aptId,
        IFormFileCollection? files,
        int mainPhotoIndex,
        CancellationToken ct)
    {
        var apartment = await _context.Apartments.FindAsync([aptId], ct);
        if (apartment == null)
            return ServiceResult<object>.Fail("Квартира не найдена", 404);

        if (files == null || files.Count == 0)
            return ServiceResult<object>.Fail("Файлы не переданы", 400);

        var aptDir = Path.Combine(_uploadRoot, aptId.ToString());
        Directory.CreateDirectory(aptDir);

        bool hasExisting = await _context.ApartmentGallery.AnyAsync(g => g.ApartmentId == aptId, ct);
        int mainIndex = mainPhotoIndex >= 0 ? mainPhotoIndex : (hasExisting ? -1 : 0);
        var added = new List<ApartmentGallery>();

        for (int i = 0; i < files.Count; i++)
        {
            var file = files[i];
            if (file.Length == 0) continue;

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext)) continue;

            await using var stream = file.OpenReadStream();
            var fileName = await ImageHelper.SaveAsWebp(stream, aptDir);

            added.Add(new ApartmentGallery
            {
                ApartmentId = aptId,
                ImagePath = $"/uploads/{aptId}/{fileName}",
                IsMain = i == mainIndex
            });
        }

        if (added.Count == 0)
            return ServiceResult<object>.Fail("Ни один файл не прошёл проверку типа", 400);

        if (!hasExisting && !added.Any(p => p.IsMain))
            added[0].IsMain = true;

        if (added.Any(p => p.IsMain))
        {
            await _context.ApartmentGallery
                .Where(g => g.ApartmentId == aptId && g.IsMain)
                .ExecuteUpdateAsync(s => s.SetProperty(g => g.IsMain, false), ct);
        }

        _context.ApartmentGallery.AddRange(added);
        await _context.SaveChangesAsync(ct);

        return ServiceResult<object>.Ok(new { message = $"Загружено фото: {added.Count}" });
    }

    public async Task<ServiceResult<object>> DeleteAsync(int aptId, int photoId, CancellationToken ct)
    {
        var photo = await _context.ApartmentGallery
            .FirstOrDefaultAsync(g => g.Id == photoId && g.ApartmentId == aptId, ct);
        if (photo == null)
            return ServiceResult<object>.Fail("Фото не найдено", 404);

        var oldPath = photo.ImagePath;

        if (photo.IsMain)
        {
            var next = await _context.ApartmentGallery
                .Where(g => g.ApartmentId == aptId && g.Id != photoId)
                .OrderBy(g => g.Id)
                .FirstOrDefaultAsync(ct);
            if (next != null) next.IsMain = true;
        }

        _context.ApartmentGallery.Remove(photo);
        await _context.SaveChangesAsync(ct);

        TryDeleteFile(oldPath);
        return ServiceResult<object>.Ok(new { }, 204);
    }

    public async Task<ServiceResult<object>> SetMainAsync(int aptId, int photoId, CancellationToken ct)
    {
        var photo = await _context.ApartmentGallery
            .FirstOrDefaultAsync(g => g.Id == photoId && g.ApartmentId == aptId, ct);
        if (photo == null)
            return ServiceResult<object>.Fail("Фото не найдено", 404);

        await _context.ApartmentGallery
            .Where(g => g.ApartmentId == aptId && g.IsMain)
            .ExecuteUpdateAsync(s => s.SetProperty(g => g.IsMain, false), ct);

        photo.IsMain = true;
        await _context.SaveChangesAsync(ct);

        return ServiceResult<object>.Ok(new { }, 204);
    }

    private void TryDeleteFile(string? imagePath)
    {
        const string prefix = "/uploads/";
        if (string.IsNullOrEmpty(imagePath) || !imagePath.StartsWith(prefix, StringComparison.Ordinal))
            return;

        var root = Path.GetFullPath(_uploadRoot) + Path.DirectorySeparatorChar;
        var diskPath = Path.GetFullPath(Path.Combine(_uploadRoot, imagePath[prefix.Length..]));

        if (diskPath.StartsWith(root, StringComparison.Ordinal) && File.Exists(diskPath))
            File.Delete(diskPath);
    }
}