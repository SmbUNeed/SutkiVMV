using SutkiVMVCS.Data.Models;
using SutkiVMVCS.DTOs.Amenities;
using SutkiVMVCS.DTOs.Apartments;
using SutkiVMVCS.DTOs.Bookings;
using SutkiVMVCS.DTOs.Gallery;
using SutkiVMVCS.DTOs.Nearby;
using SutkiVMVCS.DTOs.Rules;

namespace SutkiVMVCS.Mappers;

public static class ApartmentMappings
{
    public static ApartmentDto ToDto(this Apartment a) => new()
    {
        Id = a.Id,
        AdminTag = a.AdminTag,
        Title = a.Title,
        Address = a.Address,
        Description = a.Description,
        Guests = a.Guests,
        GuestOverpayment = a.GuestOverpayment,
        PricePerNight = a.PricePerNight,
        RoomsCount = a.RoomsCount,
        Area = a.Area,
        IsActive = a.IsActive,
        IsDeleted = a.IsDeleted,
        MainImage = a.ApartmentGallery.FirstOrDefault(g => g.IsMain)?.ImagePath
                     ?? a.ApartmentGallery.FirstOrDefault()?.ImagePath,
        Gallery = a.ApartmentGallery
                     .OrderByDescending(g => g.IsMain)
                     .Select(g => new GalleryItemDto { Id = g.Id, ImagePath = g.ImagePath, IsMain = g.IsMain })
                     .ToList(),
        Amenities = a.ApartmentAmenities
                     .Select(aa => new AmenityDto { Id = aa.Amenity.Id, Name = aa.Amenity.Name, Icon = aa.Amenity.Icon })
                     .ToList(),
        Bookings = a.Bookings
                     .Select(b => new BookingDto { Id = b.Id, StartDate = b.StartDate, EndDate = b.EndDate, Guests = b.Guests, Status = b.Status.ToString() })
                     .ToList(),
        Rules = a.Rules
                     .Select(ar => new RuleDto { Id = ar.Rule.Id, Icon = ar.Rule.Icon, Text = ar.Rule.Text })
                     .ToList(),
        Nearby = a.Nearby
                     .Select(an => new NearbyPlaceDto
                     {
                         Id = an.NearbyPlace.Id,
                         Icon = an.NearbyPlace.Icon,
                         Name = an.NearbyPlace.Name,
                         Distance = an.Distance,
                         WikiPlaceId = an.NearbyPlace.WikiPlaceId
                     }).ToList()
    };

    public static ApartmentDetailDto ToDetailDto(this Apartment a, List<BusyPeriodDto> busyPeriods) => new()
    {
        Id = a.Id,
        AdminTag = a.AdminTag,
        Title = a.Title,
        Address = a.Address,
        Description = a.Description,
        Guests = a.Guests,
        GuestOverpayment = a.GuestOverpayment,
        PricePerNight = a.PricePerNight,
        RoomsCount = a.RoomsCount,
        Area = a.Area,
        IsActive = a.IsActive,
        IsDeleted = a.IsDeleted,
        MainImage = a.ApartmentGallery.FirstOrDefault(g => g.IsMain)?.ImagePath
                     ?? a.ApartmentGallery.FirstOrDefault()?.ImagePath,
        Gallery = a.ApartmentGallery
                     .OrderByDescending(g => g.IsMain)
                     .Select(g => new GalleryItemDto { Id = g.Id, ImagePath = g.ImagePath, IsMain = g.IsMain })
                     .ToList(),
        Amenities = a.ApartmentAmenities
                     .Select(aa => new AmenityDto { Id = aa.Amenity.Id, Name = aa.Amenity.Name, Icon = aa.Amenity.Icon })
                     .ToList(),
        BusyPeriods = busyPeriods,
        Rules = a.Rules
                     .Select(ar => new RuleDto { Id = ar.Rule.Id, Icon = ar.Rule.Icon, Text = ar.Rule.Text })
                     .ToList(),
        Nearby = a.Nearby
                     .Select(an => new NearbyPlaceDto
                     {
                         Id = an.NearbyPlace.Id,
                         Icon = an.NearbyPlace.Icon,
                         Name = an.NearbyPlace.Name,
                         Distance = an.Distance,
                         WikiPlaceId = an.NearbyPlace.WikiPlaceId
                     }).ToList()
    };
}
