namespace SutkiVMVCS.DTOs.Apartments;

public record AdminApartmentSummaryDto(
    int Id,
    string Title,
    string AdminTag,
    string? MainImage,
    decimal PricePerNight,
    bool IsDeleted,
    bool IsActive
);