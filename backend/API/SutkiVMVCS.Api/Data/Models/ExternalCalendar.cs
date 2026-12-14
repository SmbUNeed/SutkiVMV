namespace SutkiVMVCS.Data.Models;

public class ExternalCalendar
{
    public int Id { get; set; }
    public int ApartmentId { get; set; }
    public string Name { get; set; } = "";
    public string ICalUrl { get; set; } = "";
    public DateTime? LastSync { get; set; }

    public Apartment Apartment { get; set; } = null!;
}
