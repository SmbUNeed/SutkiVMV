namespace SutkiVMVCS.DTOs.Auth;

public class AuthResponseDto
{
    public string Token { get; set; } = "";
    public UserDto User { get; set; } = null!;
}