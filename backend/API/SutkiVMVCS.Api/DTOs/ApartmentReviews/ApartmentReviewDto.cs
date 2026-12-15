namespace SutkiVMVCS.DTOs.ApartmentReviews;

public class ApartmentReviewDto
{
    public int Id { get; set; }
    public int UserName { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = null!;
    public DateTime Date { get; set; }
}
