namespace SutkiVMVCS.DTOs.Reviews;

public class ReviewDto
{
    public int Id { get; set; }
    public string ClientName { get; set; } = "Неизвестный";
    public int Rating { get; set; }
    public string Comment { get; set; } = null!;
    public DateTime Date { get; set; }
}
