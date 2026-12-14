namespace SutkiVMVCS.DTOs.Nearby;

public class NearbyPlaceDto
{
    public int Id { get; set; }
    public string Icon { get; set; } = "";
    public string Name { get; set; } = "";
    public string Distance { get; set; } = "";
    public int? WikiPlaceId { get; set; }
}