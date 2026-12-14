namespace SutkiVMVCS.DTOs.Clients;

public class UpdateProfileDto
{
    public string FullName { get; set; } = "";
    public string PhoneNumber { get; set; } = "";
    public string? NewPassword { get; set; }
}