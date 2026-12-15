namespace SutkiVMVCS.Data.Models;

/// <summary>
/// Учётная запись для входа.
/// Разделена с Client намеренно:
///   Client = контактные данные для бронирования,
///   User   = credentials для аутентификации.
/// Связь через Client.UserId (один-к-одному, необязательная).
/// </summary>
public class User
{
    public int Id { get; set; }
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = "User";
    public DateTime CreatedAt { get; set; }
    public bool EmailConfirmed { get; set; } = false;
    public string? EmailConfirmToken { get; set; }
    public DateTime? EmailConfirmTokenExp { get; set; }
    public bool IsBanned { get; set; } = false;
    public string? PasswordResetToken { get; set; }
    public DateTime? PasswordResetExpiry { get; set; }

    public ICollection<ApartmentReview> Reviews { get; set; } = [];
}
