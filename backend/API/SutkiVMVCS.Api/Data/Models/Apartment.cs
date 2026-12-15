using System.ComponentModel.DataAnnotations.Schema;

namespace SutkiVMVCS.Data.Models;

public class Apartment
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

    public ICollection<Booking> Bookings { get; set; } = [];
    public ICollection<ExternalBooking> ExternalBookings { get; set; } = [];
    public ICollection<ApartmentAmenity> ApartmentAmenities { get; set; } = [];
    public ICollection<ApartmentGallery> ApartmentGallery { get; set; } = [];
    public ICollection<ApartmentRule> Rules { get; set; } = [];
    public ICollection<ApartmentNearbyPlace> Nearby { get; set; } = [];
    public ICollection<ApartmentReview> Reviews { get; set; } = [];

    [NotMapped]
    public ApartmentGallery? MainImage => ApartmentGallery?.FirstOrDefault(g => g.IsMain);
}
