using System.ComponentModel.DataAnnotations;

namespace SutkiVMVCS.DTOs.WikiPlaces;

public class UpdateWikiPlaceDto
{
    [Required] public string Name { get; set; } = "";
    [Required] public string Description { get; set; } = "";
    public string PhotoPath { get; set; } = "";
    [Required] public string Type { get; set; } = "other";
    public int? NearbyPlaceId { get; set; }
}