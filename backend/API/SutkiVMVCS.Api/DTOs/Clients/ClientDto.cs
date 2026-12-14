namespace SutkiVMVCS.DTOs.Clients;

public class ClientDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string PhoneNumber { get; set; } = "";
    public string Email { get; set; } = "";
    public int? UserId { get; set; }
    public string? AdminTag { get; set; }
    public string? AdminNote { get; set; }
    public bool InBlackList { get; set; } = false;
}