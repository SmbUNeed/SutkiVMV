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

        public static AdminBookingDto ToAdminDto(this Booking b) => new()
        {
            Id = b.Id,
            ApartmentId = b.ApartmentId,
            ApartmentTitle = b.Apartment?.Title ?? "",
            ClientId = b.ClientId,
            ClientTag = b.Client?.AdminTag ?? "",
            ClientName = b.Client?.FullName ?? "",
            ClientPhone = b.Client?.PhoneNumber ?? "",
            StartDate = b.StartDate,
            EndDate = b.EndDate,
            TotalPrice = b.TotalPrice,
            BasePrice = b.BasePrice,
            DiscountAmount = b.DiscountAmount,
            PrepaymentAmount = b.PrepaymentAmount,
            PaidAmount = b.PaidAmount,
            Status = b.Status.ToString(),
            Source = b.Source.ToString(),
            CreatedAt = b.CreatedAt,
            Guests = b.Guests,
            PublicToken = b.PublicToken
        };
    }
}
