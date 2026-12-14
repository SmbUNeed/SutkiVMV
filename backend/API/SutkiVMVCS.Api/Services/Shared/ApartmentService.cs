using Microsoft.EntityFrameworkCore;
using SutkiVMVCS.Data;
using SutkiVMVCS.Data.Models;
using SutkiVMVCS.Domain.Enums;
using SutkiVMVCS.DTOs.Apartments;
using SutkiVMVCS.DTOs.Bookings;
using SutkiVMVCS.DTOs.Common;
using SutkiVMVCS.DTOs.Nearby;
using SutkiVMVCS.DTOs.Rules;
using SutkiVMVCS.Mappers;

namespace SutkiVMVCS.Services.Shared;

public class ApartmentService
{
    private readonly AppDbContext _context;

    public ApartmentService(AppDbContext context) => _context = context;

    // ── Квартиры ──────────────────────────────────────────────────────────

    public async Task<ServiceResult<ApartmentDetailDto>> GetByIdAsync(int id, CancellationToken ct)
    {
        var apt = await _context.Apartments
            .Include(a => a.ApartmentGallery)
            .Include(a => a.ApartmentAmenities).ThenInclude(aa => aa.Amenity)
            .Include(a => a.Rules).ThenInclude(ar => ar.Rule)
            .Include(a => a.Nearby).ThenInclude(an => an.NearbyPlace)
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted, ct);

        if (apt == null)
            return ServiceResult<ApartmentDetailDto>.Fail("Квартира не найдена", 404);

        var bookings = await _context.Bookings
            .Where(b => b.ApartmentId == id && b.Status != BookingStatus.Canceled)
            .Select(b => new BusyPeriodDto(
                b.StartDate.ToString("yyyy-MM-dd"),
                b.EndDate.ToString("yyyy-MM-dd")))
            .ToListAsync(ct);

        var external = await _context.ExternalBookings
            .Where(eb => eb.ApartmentId == id)
            .Select(eb => new BusyPeriodDto(
                eb.StartDate.ToString("yyyy-MM-dd"),
                eb.EndDate.ToString("yyyy-MM-dd")))
            .ToListAsync(ct);

        var busyPeriods = bookings.Concat(external).ToList();

        return ServiceResult<ApartmentDetailDto>.Ok(apt.ToDetailDto(busyPeriods));
    }

    public async Task<ServiceResult<ApartmentDto>> GetByIdAdminAsync(int id, CancellationToken ct)
    {
        var apt = await _context.Apartments
            .Include(a => a.ApartmentGallery)
            .Include(a => a.ApartmentAmenities).ThenInclude(aa => aa.Amenity)
            .Include(a => a.Rules).ThenInclude(ar => ar.Rule)
            .Include(a => a.Nearby).ThenInclude(an => an.NearbyPlace)
            .Include(a => a.Bookings)
            .Include(a => a.ExternalBookings)
            .AsNoTracking()
            .AsSplitQuery()
            .FirstOrDefaultAsync(a => a.Id == id, ct);

        if (apt == null)
            return ServiceResult<ApartmentDto>.Fail("Квартира не найдена", 404);

        return ServiceResult<ApartmentDto>.Ok(apt.ToDto());
    }

    public async Task<List<ApartmentDto>> GetAllAsync(CancellationToken ct)
    {
        var apts = await _context.Apartments
            .Include(a => a.ApartmentGallery)
            .Include(a => a.ApartmentAmenities).ThenInclude(aa => aa.Amenity)
            .Include(a => a.Rules).ThenInclude(ar => ar.Rule)
            .Include(a => a.Nearby).ThenInclude(an => an.NearbyPlace)
            .Include(a => a.Bookings)
            .AsNoTracking()
            .ToListAsync(ct);

        return apts.Select(a => a.ToDto()).ToList();
    }

    public async Task<List<AdminApartmentSummaryDto>> GetAdminSummaryAsync(CancellationToken ct)
    {
        return await _context.Apartments
            .Select(a => new AdminApartmentSummaryDto(
                a.Id,
                a.Title,
                a.AdminTag,
                a.ApartmentGallery.Where(g => g.IsMain).Select(g => g.ImagePath).FirstOrDefault()
                    ?? a.ApartmentGallery.Select(g => g.ImagePath).FirstOrDefault(),
                a.PricePerNight,
                a.IsDeleted,
                a.IsActive
            ))
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<List<ApartmentShortDto>> GetShortAsync(CancellationToken ct)
    {
        var apartments = await _context.Apartments
            .Select(a => new { a.Id, a.Title, a.AdminTag })
            .ToListAsync(ct);

        var internalBusy = await _context.Bookings
            .Where(b => b.Status != BookingStatus.Canceled)
            .Select(b => new { b.ApartmentId, b.StartDate, b.EndDate })
            .ToListAsync(ct);

        var externalBusy = await _context.ExternalBookings
            .Select(e => new { e.ApartmentId, e.StartDate, e.EndDate })
            .ToListAsync(ct);

        return apartments.Select(a => new ApartmentShortDto
        {
            Id = a.Id,
            Title = a.Title,
            AdminTag = a.AdminTag,
            BusyDates = internalBusy.Where(b => b.ApartmentId == a.Id)
                .Concat(externalBusy.Where(e => e.ApartmentId == a.Id))
                .Select(b => new BusyPeriodDto(
                    b.StartDate.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'"),
                    b.EndDate.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'")))
                .ToList()
        }).ToList();
    }

    public async Task<List<ApartmentDto>> GetDetailedAsync(CancellationToken ct)
    {
        var apts = await _context.Apartments
            .Where(a => a.IsActive && !a.IsDeleted)
            .Include(a => a.ApartmentGallery)
            .Include(a => a.ApartmentAmenities).ThenInclude(aa => aa.Amenity)
            .Include(a => a.Bookings)
            .Include(a => a.Rules).ThenInclude(ar => ar.Rule)
            .Include(a => a.Nearby).ThenInclude(an => an.NearbyPlace)
            .AsNoTracking()
            .ToListAsync(ct);

        return apts.Select(a => a.ToDto()).ToList();
    }

    public async Task<List<ApartmentSummaryDto>> GetSummaryAsync(CancellationToken ct)
    {
        return await _context.Apartments
            .Where(a => a.IsActive && !a.IsDeleted)
            .Select(a => new ApartmentSummaryDto(
                a.Id,
                a.Title,
                a.ApartmentGallery.Where(g => g.IsMain).Select(g => g.ImagePath).FirstOrDefault()
                    ?? a.ApartmentGallery.Select(g => g.ImagePath).FirstOrDefault(),
                a.PricePerNight,
                a.Guests,
                a.Area,
                a.RoomsCount,
                a.ApartmentAmenities
                    .OrderBy(aa => aa.Amenity.Name)
                    .Select(aa => aa.Amenity.Name)
                    .ToList()
            ))
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<List<ApartmentDto>> FilterAsync(decimal? minPrice, decimal? maxPrice, int? rooms, CancellationToken ct)
    {
        var query = _context.Apartments
            .Where(a => a.IsActive && !a.IsDeleted)
            .Include(a => a.ApartmentGallery)
            .Include(a => a.ApartmentAmenities).ThenInclude(aa => aa.Amenity)
            .Include(a => a.Rules).ThenInclude(ar => ar.Rule)
            .Include(a => a.Nearby).ThenInclude(an => an.NearbyPlace)
            .AsNoTracking()
            .AsQueryable();

        if (minPrice.HasValue) query = query.Where(a => a.PricePerNight >= minPrice.Value);
        if (maxPrice.HasValue) query = query.Where(a => a.PricePerNight <= maxPrice.Value);
        if (rooms.HasValue) query = query.Where(a => a.RoomsCount == rooms.Value);

        var apts = await query.ToListAsync(ct);
        return apts.Select(a => a.ToDto()).ToList();
    }

    public async Task<ApartmentDto> CreateAsync(CreateApartmentDto dto, CancellationToken ct)
    {
        var apartment = new Apartment
        {
            AdminTag = dto.AdminTag,
            Title = dto.Title,
            Address = dto.Address,
            Description = dto.Description,
            Guests = dto.Guests,
            PricePerNight = dto.PricePerNight,
            RoomsCount = dto.RoomsCount,
            Area = dto.Area,
            IsActive = dto.IsActive
        };

        _context.Apartments.Add(apartment);
        await _context.SaveChangesAsync(ct);
        return apartment.ToDto();
    }

    public async Task<ServiceResult<object>> UpdateAsync(int id, Apartment updated, CancellationToken ct)
    {
        var apt = await _context.Apartments.FindAsync([id], ct);
        if (apt == null)
            return ServiceResult<object>.Fail("Квартира не найдена", 404);

        apt.AdminTag = updated.AdminTag;
        apt.Title = updated.Title;
        apt.Address = updated.Address;
        apt.Description = updated.Description;
        apt.PricePerNight = updated.PricePerNight;
        apt.RoomsCount = updated.RoomsCount;
        apt.Guests = updated.Guests;
        apt.GuestOverpayment = updated.GuestOverpayment;
        apt.Area = updated.Area;
        apt.IsActive = updated.IsActive;

        await _context.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { }, 204);
    }

    public async Task<ServiceResult<object>> SetAmenitiesAsync(int id, SetIdsDto dto, CancellationToken ct)
    {
        var apt = await _context.Apartments.FindAsync([id], ct);
        if (apt == null)
            return ServiceResult<object>.Fail("Квартира не найдена", 404);

        var old = await _context.ApartmentAmenities.Where(aa => aa.ApartmentId == id).ToListAsync(ct);
        _context.ApartmentAmenities.RemoveRange(old);

        var requestedIds = dto.Ids.Distinct().ToList();
        var validIds = await _context.Amenities
            .Where(a => requestedIds.Contains(a.Id))
            .Select(a => a.Id)
            .ToListAsync(ct);

        foreach (var amenityId in validIds)
            _context.ApartmentAmenities.Add(new ApartmentAmenity { ApartmentId = id, AmenityId = amenityId });

        await _context.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { }, 204);
    }

    public async Task<ServiceResult<object>> SetRulesAsync(int id, SetIdsDto dto, CancellationToken ct)
    {
        if (!await _context.Apartments.AnyAsync(a => a.Id == id && !a.IsDeleted, ct))
            return ServiceResult<object>.Fail("Квартира не найдена", 404);

        var old = await _context.ApartmentRules.Where(ar => ar.ApartmentId == id).ToListAsync(ct);
        _context.ApartmentRules.RemoveRange(old);

        var requestedIds = dto.Ids.Distinct().ToList();
        var validIds = await _context.Rules
            .Where(r => requestedIds.Contains(r.Id))
            .Select(r => r.Id)
            .ToListAsync(ct);

        foreach (var ruleId in validIds)
            _context.ApartmentRules.Add(new ApartmentRule { ApartmentId = id, RuleId = ruleId });

        await _context.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { }, 204);
    }

    public async Task<ServiceResult<object>> AddNearbyToApartmentAsync(int id, AddNearbyToApartmentDto dto, CancellationToken ct)
    {
        var exists = await _context.Set<ApartmentNearbyPlace>()
            .AnyAsync(x => x.ApartmentId == id && x.NearbyPlaceId == dto.NearbyPlaceId, ct);
        if (exists)
            return ServiceResult<object>.Fail("Место уже добавлено", 409);

        _context.Set<ApartmentNearbyPlace>().Add(new ApartmentNearbyPlace
        {
            ApartmentId = id,
            NearbyPlaceId = dto.NearbyPlaceId,
            Distance = dto.Distance
        });

        await _context.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { }, 204);
    }

    public async Task<ServiceResult<object>> RemoveRuleAsync(int id, int ruleId, CancellationToken ct)
    {
        var link = await _context.ApartmentRules
            .FirstOrDefaultAsync(x => x.ApartmentId == id && x.RuleId == ruleId, ct);
        if (link == null)
            return ServiceResult<object>.Fail("Связь не найдена", 404);

        _context.ApartmentRules.Remove(link);
        await _context.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { }, 204);
    }

    public async Task<ServiceResult<object>> RemoveNearbyAsync(int id, int nearbyPlaceId, CancellationToken ct)
    {
        var link = await _context.Set<ApartmentNearbyPlace>()
            .FirstOrDefaultAsync(x => x.ApartmentId == id && x.NearbyPlaceId == nearbyPlaceId, ct);
        if (link == null)
            return ServiceResult<object>.Fail("Связь не найдена", 404);

        _context.Set<ApartmentNearbyPlace>().Remove(link);
        await _context.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { }, 204);
    }

    public async Task<ServiceResult<object>> RestoreAsync(int id, CancellationToken ct)
    {
        var apt = await _context.Apartments.FindAsync([id], ct);
        if (apt == null)
            return ServiceResult<object>.Fail("Квартира не найдена", 404);

        apt.IsDeleted = false;
        apt.IsActive = true;
        await _context.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { }, 204);
    }

    public async Task<ServiceResult<object>> DeleteAsync(int id, CancellationToken ct)
    {
        var apt = await _context.Apartments.FindAsync([id], ct);
        if (apt == null)
            return ServiceResult<object>.Fail("Квартира не найдена", 404);

        apt.IsDeleted = true;
        apt.IsActive = false;
        await _context.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { }, 204);
    }

    public async Task<ServiceResult<object>> ChangeActivityAsync(int id, bool isActive, CancellationToken ct)
    {
        var apt = await _context.Apartments.FindAsync([id], ct);
        if (apt == null)
            return ServiceResult<object>.Fail("Квартира не найдена", 404);

        apt.IsActive = isActive;
        await _context.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { }, 204);
    }

    // ── Глобальные правила ────────────────────────────────────────────────

    public async Task<List<RuleDto>> GetAllRulesAsync(CancellationToken ct)
    {
        return await _context.Rules
            .AsNoTracking()
            .Select(r => new RuleDto { Id = r.Id, Icon = r.Icon, Text = r.Text })
            .ToListAsync(ct);
    }

    public async Task<RuleDto> CreateRuleAsync(CreateRuleDto dto, CancellationToken ct)
    {
        var rule = new Rule { Icon = dto.Icon, Text = dto.Text };
        _context.Rules.Add(rule);
        await _context.SaveChangesAsync(ct);
        return new RuleDto { Id = rule.Id, Icon = rule.Icon, Text = rule.Text };
    }

    public async Task<ServiceResult<object>> DeleteRuleAsync(int ruleId, CancellationToken ct)
    {
        var rule = await _context.Rules.FindAsync([ruleId], ct);
        if (rule == null)
            return ServiceResult<object>.Fail("Правило не найдено", 404);

        _context.Rules.Remove(rule);
        await _context.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { }, 204);
    }

    public async Task<ServiceResult<object>> UpdateRuleAsync(int ruleId, CreateRuleDto dto, CancellationToken ct)
    {
        var rule = await _context.Rules.FindAsync([ruleId], ct);
        if (rule == null)
            return ServiceResult<object>.Fail("Правило не найдено", 404);

        rule.Text = dto.Text;
        rule.Icon = dto.Icon;
        await _context.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { }, 204);
    }

    // ── Глобальные места рядом ────────────────────────────────────────────

    public async Task<List<NearbyPlaceDto>> GetAllNearbyPlacesAsync(CancellationToken ct)
    {
        return await _context.NearbyPlaces
            .AsNoTracking()
            .Select(n => new NearbyPlaceDto
            {
                Id = n.Id,
                Icon = n.Icon,
                Name = n.Name,
                WikiPlaceId = n.WikiPlaceId
            })
            .ToListAsync(ct);
    }

    public async Task<NearbyPlaceDto> CreateNearbyPlaceAsync(CreateNearbyDto dto, CancellationToken ct)
    {
        var place = new NearbyPlace
        {
            Icon = dto.Icon,
            Name = dto.Name,
            WikiPlaceId = dto.WikiPlaceId
        };
        _context.NearbyPlaces.Add(place);
        await _context.SaveChangesAsync(ct);
        return new NearbyPlaceDto
        {
            Id = place.Id,
            Icon = place.Icon,
            Name = place.Name,
            WikiPlaceId = place.WikiPlaceId
        };
    }

    public async Task<ServiceResult<object>> DeleteNearbyPlaceAsync(int nearbyId, CancellationToken ct)
    {
        var place = await _context.NearbyPlaces.FindAsync([nearbyId], ct);
        if (place == null)
            return ServiceResult<object>.Fail("Место не найдено", 404);

        _context.NearbyPlaces.Remove(place);
        await _context.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { }, 204);
    }

    public async Task<ServiceResult<object>> UpdateNearbyPlaceAsync(int nearbyId, CreateNearbyDto dto, CancellationToken ct)
    {
        var place = await _context.NearbyPlaces.FindAsync([nearbyId], ct);
        if (place == null)
            return ServiceResult<object>.Fail("Место не найдено", 404);

        place.Name = dto.Name;
        place.Icon = dto.Icon;
        place.WikiPlaceId = dto.WikiPlaceId;
        await _context.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { }, 204);
    }
}