namespace SutkiVMVCS.DTOs.Bookings;

public class AdminBookingDto
{
    public int Id { get; set; }
    public int ApartmentId { get; set; }
    public string ApartmentTitle { get; set; } = "";
    public int ClientId { get; set; }
    public string ClientTag { get; set; } = "";
    public string ClientName { get; set; } = "";
    public string ClientPhone { get; set; } = "";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal TotalPrice { get; set; }
    public string Status { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public int Nights => (EndDate - StartDate).Days;
    public string Source { get; set; } = "AdminManual";
    public int Guests { get; set; }
    public decimal BasePrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal PrepaymentAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public string PublicToken { get; set; } = "";
}