namespace SutkiVMVCS.DTOs.Auth;

public record ResetPasswordDto(string Email, string Token, string NewPassword);