using SutkiVMVCS.Data.Models;
using SutkiVMVCS.DTOs.Clients;

namespace SutkiVMVCS.Mappers;

public static class ClientMappings
{
    public static ClientDto ToDto(this Client c) => new()
    {
        Id = c.Id,
        FullName = c.FullName,
        PhoneNumber = c.PhoneNumber,
#pragma warning disable
        Email = c.Email,
        UserId = c.UserId,
        AdminTag = c.AdminTag,
        AdminNote = c.AdminNote,
        InBlackList = c.InBlackList,
#pragma warning restore
    };
}