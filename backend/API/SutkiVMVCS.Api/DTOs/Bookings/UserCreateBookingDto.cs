namespace SutkiVMVCS.DTOs.Bookings;

public class UserCreateBookingDto
{
    public int ApartmentId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int Guests { get; set; } = 0;
    public bool PayInFull { get; set; } = false;
}