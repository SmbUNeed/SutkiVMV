namespace SutkiVMVCS.DTOs.Apartments;

public record ApartmentSummaryDto(
    int Id,
    string Title,
    string? MainImage,
    decimal PricePerNight,
    int Guests,
    decimal Area,
    int RoomsCount,
    List<string> Amenities
);