namespace SutkiVMVCS.Data.Models;

public class NearbyPlace
{
    public int Id { get; set; }
    public string Icon { get; set; } = "";
    public string Name { get; set; } = "";
    public int? WikiPlaceId { get; set; }
    public WikiPlace? WikiPlace { get; set; }
    public ICollection<ApartmentNearbyPlace> Apartments { get; set; } = [];
}