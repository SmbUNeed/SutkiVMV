using System.ComponentModel.DataAnnotations;

namespace SutkiVMVCS.DTOs.Clients;

public class CreateClientDto
{
    [MaxLength(200)] public string FullName { get; set; } = "";
    [Required, MaxLength(20)] public string PhoneNumber { get; set; } = "";
    [EmailAddress] public string? Email { get; set; } = null;
    [MaxLength(200)] public string? AdminTag { get; set; }
    [MaxLength(200)] public string? AdminNote { get; set; }
    public bool InBlackList { get; set; } = false;
}