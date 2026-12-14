namespace SutkiVMVCS.DTOs.Bookings;

public record GuestBookingDto(
    int ApartmentId,
    DateTime StartDate,
    DateTime EndDate,
    int Guests,
    string FullName,
    string PhoneNumber,
    bool PayInFull
    );