using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SutkiVMVCS.DTOs.Bookings;
using SutkiVMVCS.DTOs.Payments;
using SutkiVMVCS.Services.Shared;

namespace SutkiVMVCS.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BookingsController : ApiControllerBase
{
    private readonly BookingService _bookingService;

    public BookingsController(BookingService bookingService)
    {
        _bookingService = bookingService;
    }

    // GET /api/bookings — для административной панели
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IEnumerable<AdminBookingDto>>> GetAll(CancellationToken ct) =>
        Ok(await _bookingService.GetAllAsync(ct));

    // GET /api/bookings/apartment/{apartmentId}
    [HttpGet("apartment/{apartmentId:int}")]
    public async Task<ActionResult<IEnumerable<BookingDto>>> GetByApartment(int apartmentId, CancellationToken ct) =>
        Ok(await _bookingService.GetByApartmentAsync(apartmentId, ct));

    // GET /api/bookings/client/{clientId}
    [HttpGet("client/{clientId:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IEnumerable<AdminBookingDto>>> GetByClient(int clientId, CancellationToken ct) =>
        Ok(await _bookingService.GetByClientAsync(clientId, ct));

    // POST /api/bookings — создание брони администратором
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<AdminBookingDto>> Create(CreateBookingDto dto, CancellationToken ct) =>
        FromActionResult(await _bookingService.CreateAdminAsync(dto, ct));

    // PATCH /api/bookings/{id}/status — изменить статус (confirm / cancel)
    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ChangeStatus(int id, [FromBody] ChangeStatusDto dto, CancellationToken ct) =>
        FromResult(await _bookingService.ChangeStatusAsync(id, dto.Status, ct));

    // PATCH /api/bookings/{id}/cancel — быстрая отмена (обратная совместимость)
    [HttpPatch("{id:int}/cancel")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct) =>
        FromResult(await _bookingService.CancelAsync(id, ct));

    [HttpPatch("{id:int}/confirm")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Confirm(int id, CancellationToken ct) =>
        FromResult(await _bookingService.ConfirmAsync(id, ct));

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, [FromBody] CreateBookingDto dto, CancellationToken ct) =>
        FromResult(await _bookingService.UpdateAsync(id, dto, ct));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        FromResult(await _bookingService.DeleteAsync(id, ct));

    [HttpGet("{id:int}/public/{token}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetPublicBooking(int id, string token, CancellationToken ct) =>
        FromResult(await _bookingService.GetPublicBookingAsync(id, token, ct));

    [HttpPost("{id:int}/public/{token}/pay")]
    [AllowAnonymous]
    public async Task<IActionResult> PayPublic(int id, string token, [FromBody] PayPublicRequest dto, CancellationToken ct) =>
        FromResult(await _bookingService.PayPublicAsync(id, token, dto, ct));
}