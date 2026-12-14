using SutkiVMVCS.DTOs.Amenities;
using SutkiVMVCS.DTOs.Bookings;
using SutkiVMVCS.DTOs.Gallery;
using SutkiVMVCS.DTOs.Nearby;
using SutkiVMVCS.DTOs.Rules;

namespace SutkiVMVCS.DTOs.Apartments;

public class ApartmentDetailDto
{
    public int Id { get; set; }
    public string AdminTag { get; set; } = "";
    public string Title { get; set; } = "";
    public string Address { get; set; } = "";
    public string Description { get; set; } = "";
    public int Guests { get; set; }
    public decimal GuestOverpayment { get; set; }
    public decimal PricePerNight { get; set; }
    public int RoomsCount { get; set; }
    public decimal Area { get; set; }
    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }
    public string? MainImage { get; set; }

    public List<GalleryItemDto> Gallery { get; set; } = [];
    public List<AmenityDto> Amenities { get; set; } = [];
    public List<BusyPeriodDto> BusyPeriods { get; set; } = [];
    public List<RuleDto> Rules { get; set; } = [];
    public List<NearbyPlaceDto> Nearby { get; set; } = [];
}