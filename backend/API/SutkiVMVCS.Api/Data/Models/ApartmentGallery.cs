namespace SutkiVMVCS.Data.Models;

public class ApartmentGallery
{
    public int Id { get; set; }
    public int ApartmentId { get; set; }
    public string ImagePath { get; set; } = "";
    public bool IsMain { get; set; }
    public Apartment Apartment { get; set; } = null!;
}
