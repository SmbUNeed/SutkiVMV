using SutkiVMVCS.Data.Models;
using SutkiVMVCS.DTOs.WikiPlaces;

namespace SutkiVMVCS.Mappers;

public static class WikiPlaceMappings
{
    public static WikiPlaceDto ToDto(this WikiPlace wp) => new()
    {
        Id = wp.Id,
        Name = wp.Name,
        Description = wp.Description,
        PhotoPath = wp.PhotoPath,
        Type = wp.Type.ToString().ToLower(),
        NearbyPlaceId = wp.NearbyPlaceId
    };
}