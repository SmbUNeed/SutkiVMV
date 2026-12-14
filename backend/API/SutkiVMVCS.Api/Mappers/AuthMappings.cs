using SutkiVMVCS.Data.Models;
using SutkiVMVCS.DTOs.Auth;

namespace SutkiVMVCS.Mappers
{
    public static class AuthMappings
    {
        public static UserDto ToUserDto(this Client client) => new()
        {
            Id = client.User!.Id,
            Email = client.Email ?? "",
            FullName = client.FullName ?? "",
            PhoneNumber = client.PhoneNumber ?? "",
            Role = client.User.Role,
            ClientId = client.Id
        };
    }
}
