using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SutkiVMVCS.Services.Shared;

namespace SutkiVMVCS.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public abstract class ApiControllerBase : ControllerBase
    {
        protected int? TryGetUserId()
        {
            var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(raw, out var id) ? id : null;
        }

        protected int GetRequiredUserId() =>
            TryGetUserId() ?? throw new UnauthorizedAccessException("User ID claim is missing.");

        protected IActionResult FromResult<T>(ServiceResult<T> result) =>
            result.IsSuccess
                ? StatusCode(result.StatusCode, result.Value)
                : StatusCode(result.StatusCode, new { message = result.Error });

        protected ActionResult<T> FromActionResult<T>(ServiceResult<T> result) =>
            result.IsSuccess
                ? StatusCode(result.StatusCode, result.Value)
                : StatusCode(result.StatusCode, new { message = result.Error });
    }
}
