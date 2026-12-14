using SutkiVMVCS.Data.Models;
using SutkiVMVCS.DTOs.Bookings;

namespace SutkiVMVCS.Mappers
{
    public static class BookingMappings
    {
        public static BookingDetailDto ToBookingDetailDto(this Booking b) => new()
        {
            Id = b.Id,
            ApartmentId = b.ApartmentId,
            ApartmentTitle = b.Apartment.Title,
            ApartmentImage = b.Apartment.ApartmentGallery
                               .FirstOrDefault(g => g.IsMain)?.ImagePath
                          ?? b.Apartment.ApartmentGallery.FirstOrDefault()?.ImagePath,
            StartDate = b.StartDate,
            EndDate = b.EndDate,
            TotalPrice = b.TotalPrice,
            PrepaymentAmount = b.PrepaymentAmount,
            PaidAmount = b.PaidAmount,
            Status = b.Status.ToString(),
            CreatedAt = b.CreatedAt
        };
    }
}
