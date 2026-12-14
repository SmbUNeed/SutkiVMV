namespace SutkiVMVCS.DTOs.Bookings;

public class BookingDetailDto
{
    public int Id { get; set; }
    public int ApartmentId { get; set; }
    public string ApartmentTitle { get; set; } = "";
    public string? ApartmentImage { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal PrepaymentAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal TotalPrice { get; set; }
    public string Status { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public int Nights => (EndDate - StartDate).Days;
    public int Guests { get; set; }
}