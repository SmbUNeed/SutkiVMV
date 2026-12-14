namespace SutkiVMVCS.DTOs.Payments;

public record CreatePaymentDto(int BookingId, bool PayInFull = true);