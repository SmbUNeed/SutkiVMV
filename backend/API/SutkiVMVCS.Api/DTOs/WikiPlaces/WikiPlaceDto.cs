using SutkiVMVCS.DTOs.Apartments;

namespace SutkiVMVCS.DTOs.WikiPlaces;

public class WikiPlaceDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string PhotoPath { get; set; } = "";
    public string Type { get; set; } = "";
    public int? NearbyPlaceId { get; set; }

    public List<ApartmentDto> NearbyApartments { get; set; } = [];
}