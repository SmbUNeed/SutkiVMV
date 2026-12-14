namespace SutkiVMVCS.Data.Models;

public class Client
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string PhoneNumber { get; set; } = "";
    public string? Email { get; set; } = "";
    public string? AdminTag { get; set; } = null;
    public string? AdminNote { get; set; } = null;
    public bool InBlackList { get; set; } = false;

    public byte[] FullNameTrigram { get; set; } = null!;
    public byte[] PhoneNumberTrigram { get; set; } = null!;
    public byte[] EmailTrigram { get; set; } = null!;

    // null = гостевое бронирование без регистрации
    public int? UserId { get; set; }
    public User? User { get; set; }

    public ICollection<Booking> Bookings { get; set; } = [];
}