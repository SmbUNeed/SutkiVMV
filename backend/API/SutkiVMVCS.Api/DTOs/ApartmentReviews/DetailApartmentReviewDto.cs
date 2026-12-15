using SutkiVMVCS.Data.Models;

namespace SutkiVMVCS.DTOs.ApartmentReviews;

public class DetailApartmentReviewDto
{
    public int Id { get; set; }
    public int ApartmentId { get; set; }
    public int UserId { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = null!;
    public DateTime Date { get; set; }
    public Apartment Apartment { get; set; } = null!;
    public User User { get; set; } = null!;
}
