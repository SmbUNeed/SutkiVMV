using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SutkiVMVCS.Data;
using SutkiVMVCS.DTOs.Auth;
using SutkiVMVCS.DTOs.Bookings;
using SutkiVMVCS.DTOs.Clients;
using SutkiVMVCS.Services.Shared;

namespace SutkiVMVCS.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly AuthService _authService;
    private readonly BookingService _bookingService;

    public AuthController(AppDbContext context, AuthService authService, BookingService userBookingsService)
    {
        _context = context;
        _authService = authService;
        _bookingService = userBookingsService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDto dto, CancellationToken ct) =>
        FromResult(await _authService.RegisterAsync(dto, ct));

    [HttpGet("users-list")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UsersList(CancellationToken ct) =>
        Ok(await _authService.GetUsersListAsync(ct));

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto, CancellationToken ct) =>
        FromActionResult(await _authService.LoginAsync(dto, ct));

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserDto>> GetMe(CancellationToken ct) =>
        FromActionResult(await _authService.GetMeAsync(GetUserId(), ct));

    [HttpPut("me")]
    [Authorize]
    public async Task<ActionResult<UserDto>> UpdateProfile(UpdateProfileDto dto, CancellationToken ct) =>
        FromActionResult(await _authService.UpdateProfileAsync(GetUserId(), dto, ct));

    [HttpGet("my-bookings")]
    [Authorize]
    public async Task<ActionResult<IEnumerable<BookingDetailDto>>> GetMyBookings(CancellationToken ct) =>
        Ok(await _bookingService.GetMyBookingsAsync(GetUserId(), ct));

    [HttpPost("book")]
    [Authorize]
    public async Task<IActionResult> Book(UserCreateBookingDto dto, BookingService bookingService, CancellationToken ct) =>
        FromResult(await _bookingService.CreateUserBookingAsync(GetUserId(), dto, ct));

    [HttpPost("confirm-email")]
    public async Task<IActionResult> ConfirmEmail(ConfirmEmailDto dto, CancellationToken ct) =>
        FromResult(await _authService.ConfirmEmailAsync(dto, ct));

    [HttpPost("change-password-email")]
    public async Task<IActionResult> ChangeUserPassword([FromBody] string email, CancellationToken ct) =>
        FromResult(await _authService.RequestPasswordResetAsync(email, ct));

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto, CancellationToken ct) =>
        FromResult(await _authService.ResetPasswordAsync(dto, ct));

    // ──────────────────────────────────────────────────
    // PRIVATE HELPERS
    // ──────────────────────────────────────────────────

    private int GetUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private IActionResult FromResult<T>(ServiceResult<T> result) =>
        result.IsSuccess
            ? StatusCode(result.StatusCode, result.Value)
            : StatusCode(result.StatusCode, new { message = result.Error });

    private ActionResult<T> FromActionResult<T>(ServiceResult<T> result) =>
        result.IsSuccess
            ? StatusCode(result.StatusCode, result.Value)
            : StatusCode(result.StatusCode, new { message = result.Error });
}
