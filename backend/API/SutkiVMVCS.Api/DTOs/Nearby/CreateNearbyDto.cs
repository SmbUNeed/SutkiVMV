namespace SutkiVMVCS.DTOs.Nearby;

public class CreateNearbyDto
{
    public string Icon { get; set; } = "";
    public string Name { get; set; } = "";
    public int? WikiPlaceId { get; set; }
}