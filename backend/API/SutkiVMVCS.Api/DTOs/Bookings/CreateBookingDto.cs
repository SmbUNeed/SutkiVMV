namespace SutkiVMVCS.DTOs.Bookings;

public class CreateBookingDto
{
    public int ApartmentId { get; set; }
    public int ClientId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int Guests { get; set; }
    public decimal? AdminPrice { get; set; }
}