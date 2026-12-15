namespace SutkiVMVCS.Data.Models;

public class Review
{
    public int Id { get; set; }
    public int ApartmentId { get; set; }
    public int ClientId { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = null!;
    public DateTime Date { get; set; }
    public Apartment Apartment { get; set; } = null!;
    public Client Client { get; set; } = null!;

    public bool IsAnonymous { get; set; } = false;
    public bool Hidden { get; set; } = false;
}
