namespace SutkiVMVCS.Data.Models;

public class ApartmentNearbyPlace
{
    public int ApartmentId { get; set; }
    public int NearbyPlaceId { get; set; }
    public string Distance { get; set; } = "";

    public Apartment Apartment { get; set; } = null!;
    public NearbyPlace NearbyPlace { get; set; } = null!;
}