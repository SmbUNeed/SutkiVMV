using Microsoft.EntityFrameworkCore;
using SutkiVMVCS.Data;
using SutkiVMVCS.Data.Models;
using SutkiVMVCS.DTOs.Clients;
using SutkiVMVCS.Mappers;
using SutkiVMVCS.Services.Helpers;

namespace SutkiVMVCS.Services.Shared;

public class ClientService
{
    private readonly AppDbContext _context;

    public ClientService(AppDbContext context) => _context = context;

    public async Task<ServiceResult<object>> ResetPasswordAsync(int id, CancellationToken ct)
    {
        var user = await _context.Users.FindAsync([id], ct);
        if (user == null)
            return ServiceResult<object>.Fail("Клиент не найден", 404);

        return ServiceResult<object>.Fail("Клиент не найден", 404);
    }

    public async Task<List<ClientDto>> GetAllAsync(CancellationToken ct)
    {
        var clients = await _context.Clients
            .AsNoTracking()
            .ToListAsync(ct);

        return clients.Select(c => c.ToDto()).ToList();
    }

    public async Task<List<ClientDto>> SearchAsync(string? q, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(q))
            return [];

        var normalizedQuery = q.Trim().ToLower();
        var matched = await _context.FilterClientsByQuery(normalizedQuery);

        return matched.Select(c => c.ToDto()).ToList();
    }

    public async Task<ServiceResult<ClientDto>> GetByIdAsync(int id, CancellationToken ct)
    {
        var client = await _context.Clients.FindAsync([id], ct);
        if (client == null)
            return ServiceResult<ClientDto>.Fail("Клиент не найден", 404);

        return ServiceResult<ClientDto>.Ok(client.ToDto());
    }

    public async Task<ClientDto> CreateAsync(CreateClientDto dto, CancellationToken ct)
    {
        var client = new Client
        {
            FullName = dto.FullName.Trim(),
            PhoneNumber = PhoneHelper.Normalize(dto.PhoneNumber.Trim())!,
            Email = dto.Email?.Trim(),
            AdminTag = dto.AdminTag?.Trim(),
            AdminNote = dto.AdminNote?.Trim(),
            InBlackList = dto.InBlackList
        };

        _context.Clients.Add(client);
        await _context.SaveChangesAsync(ct);

        return client.ToDto();
    }

    public async Task<ServiceResult<object>> UpdateAsync(int id, CreateClientDto updated, CancellationToken ct)
    {
        var client = await _context.Clients.FindAsync([id], ct);
        if (client == null)
            return ServiceResult<object>.Fail("Клиент не найден", 404);

        client.FullName = updated.FullName.Trim();
        client.PhoneNumber = PhoneHelper.Normalize(updated.PhoneNumber.Trim())!;
        client.Email = updated.Email?.Trim();
        client.AdminTag = updated.AdminTag?.Trim();
        client.AdminNote = updated.AdminNote?.Trim();
        client.InBlackList = updated.InBlackList;

        await _context.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { }, 204);
    }

    public async Task<ServiceResult<object>> DeleteAsync(int id, CancellationToken ct)
    {
        var client = await _context.Clients.FindAsync([id], ct);
        if (client == null)
            return ServiceResult<object>.Fail("Клиент не найден", 404);

        if (client.UserId != null)
        {
            var user = await _context.Users.FindAsync([client.UserId], ct);
            if (user != null)
                _context.Users.Remove(user);
        }

        _context.Clients.Remove(client);
        await _context.SaveChangesAsync(ct);

        return ServiceResult<object>.Ok(new { }, 204);
    }
}