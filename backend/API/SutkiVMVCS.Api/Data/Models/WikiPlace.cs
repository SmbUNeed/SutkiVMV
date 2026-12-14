using SutkiVMVCS.Domain.Enums;

namespace SutkiVMVCS.Data.Models;

public class WikiPlace
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string PhotoPath { get; set; } = "";
    public WikiPlaceType Type { get; set; }
    public int? NearbyPlaceId { get; set; }
    public NearbyPlace? NearbyPlace { get; set; }
}