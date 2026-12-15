using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SutkiVMVCS.DTOs.Auth;
using SutkiVMVCS.DTOs.Bookings;
using SutkiVMVCS.DTOs.Clients;
using SutkiVMVCS.Services.Security;
using SutkiVMVCS.Services.Shared;

namespace SutkiVMVCS.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ApiControllerBase
{
    private readonly AuthService _authService;
    private readonly BookingService _bookingService;

    public AuthController(AuthService authService, BookingService userBookingsService)
    {
        _authService = authService;
        _bookingService = userBookingsService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto, CancellationToken ct) =>
        FromResult(await _authService.RegisterAsync(dto, ct));

    [HttpGet("users-list")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UsersList(CancellationToken ct) =>
        Ok(await _authService.GetUsersListAsync(ct));

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login([FromBody] LoginDto dto, CancellationToken ct) =>
        FromActionResult(await _authService.LoginAsync(dto, ct));

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserDto>> GetMe(CancellationToken ct) =>
        TryGetUserId() is int userId ? FromActionResult(await _authService.GetMeAsync(userId, ct)) : Unauthorized();

    [HttpPut("me")]
    [Authorize]
    public async Task<ActionResult<UserDto>> UpdateProfile([FromBody] UpdateProfileDto dto, CancellationToken ct) =>
        TryGetUserId() is int userId ? FromActionResult(await _authService.UpdateProfileAsync(userId, dto, ct)) : Unauthorized();

    [HttpGet("my-bookings")]
    [Authorize]
    public async Task<ActionResult<IEnumerable<BookingDetailDto>>> GetMyBookings(CancellationToken ct) =>
        TryGetUserId() is int userId ? Ok(await _bookingService.GetMyBookingsAsync(userId, ct)) : Unauthorized();

    [HttpPost("book")]
    [Authorize]
    public async Task<IActionResult> CreateUserBooking([FromBody] UserCreateBookingDto dto, CancellationToken ct) =>
        TryGetUserId() is int userId ? FromResult(await _bookingService.CreateForUserAsync(userId, dto, ct)) : Unauthorized();

    [HttpPost("confirm-email")]
    public async Task<IActionResult> ConfirmEmail([FromBody] ConfirmEmailDto dto, CancellationToken ct) =>
        FromResult(await _authService.ConfirmEmailAsync(dto, ct));

    [HttpPost("change-password-email")]
    public async Task<IActionResult> ChangeUserPassword([FromBody] string email, CancellationToken ct) =>
        FromResult(await _authService.RequestPasswordResetAsync(email, ct));

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto, CancellationToken ct) =>
        FromResult(await _authService.ResetPasswordAsync(dto, ct));
}
