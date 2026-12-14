namespace SutkiVMVCS.DTOs.Bookings;

public class BookingDto
{
    public int Id { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int Guests { get; set; }
    public string Status { get; set; } = "";
}
