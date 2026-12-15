using SutkiVMVCS.Data.Models;

namespace SutkiVMVCS.DTOs.Reviews;

public class DetailReviewDto
{
    public int Id { get; set; }
    public int ApartmentId { get; set; }
    public int ClientId { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = null!;
    public DateTime Date { get; set; }
    public Apartment Apartment { get; set; } = null!;
    public Client Client { get; set; } = null!;
}
