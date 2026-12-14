using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SutkiVMVCS.DTOs.DeviceTokens;
using SutkiVMVCS.Services.Shared;

namespace SutkiVMVCS.Controllers;

[Authorize]
[Route("api/device-tokens")]
public class DeviceTokenController : ApiControllerBase
{
    private readonly DeviceTokenService _deviceTokenService;

    public DeviceTokenController(DeviceTokenService deviceTokenService) =>
        _deviceTokenService = deviceTokenService;

    [HttpPost]
    public async Task<IActionResult> Register([FromBody] DeviceTokenDto dto, CancellationToken ct) =>
        TryGetUserId() is int userId ? FromResult(await _deviceTokenService.RegisterAsync(userId, dto.Token, ct)) : Unauthorized();
}