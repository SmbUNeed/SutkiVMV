using System.ComponentModel.DataAnnotations;

namespace SutkiVMVCS.DTOs.Apartments;

public class CreateApartmentDto
{
    public string AdminTag { get; set; } = "";
    [Required, MaxLength(200)] public string Title { get; set; } = "";
    [Required, MaxLength(300)] public string Address { get; set; } = "";
    public string Description { get; set; } = "";
    [Range(1, 50)] public int Guests { get; set; }
    [Range(0, 100000)] public decimal PricePerNight { get; set; }
    [Range(1, 20)] public int RoomsCount { get; set; }
    [Range(1, 10000)] public decimal Area { get; set; }
    public bool IsActive { get; set; } = true;
}