using Microsoft.EntityFrameworkCore;
using SutkiVMVCS.Data;
using SutkiVMVCS.Data.Models;

namespace SutkiVMVCS.Services.Shared;

public class DeviceTokenService
{
    private readonly AppDbContext _context;

    public DeviceTokenService(AppDbContext context) => _context = context;

    public async Task<ServiceResult<object>> RegisterAsync(int userId, string token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token))
            return ServiceResult<object>.Fail("Token не может быть пустым", 400);

        var normalizedToken = token.Trim();
        var existing = await _context.DeviceTokens.FirstOrDefaultAsync(t => t.UserId == userId, ct);

        if (existing != null)
        {
            existing.Token = normalizedToken;
            existing.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            _context.DeviceTokens.Add(new DeviceToken
            {
                UserId = userId,
                Token = normalizedToken,
                UpdatedAt = DateTime.UtcNow
            });
        }

        await _context.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { });
    }
}