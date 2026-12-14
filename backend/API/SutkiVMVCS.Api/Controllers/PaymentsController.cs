using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SutkiVMVCS.DTOs.Bookings;
using SutkiVMVCS.DTOs.Payments;
using SutkiVMVCS.Services.Shared;

namespace SutkiVMVCS.Controllers;

[Route("api/payments")]
public class PaymentsController : ApiControllerBase
{
    private readonly PaymentService _paymentService;

    public PaymentsController(PaymentService paymentService) => _paymentService = paymentService;

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAllPayments(CancellationToken ct) =>
        Ok(await _paymentService.GetAllPaymentsAsync(ct));

    [HttpPost("cash")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateCashPayment([FromBody] CreateAdminPaymentDto dto, CancellationToken ct) =>
        FromResult(await _paymentService.CreateCashPaymentAsync(dto, ct));

    [HttpPatch("cash/{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateCashPayment(int id, [FromBody] CreateAdminPaymentDto dto, CancellationToken ct) =>
        FromResult(await _paymentService.UpdateCashPaymentAsync(id, dto, ct));

    [HttpDelete("cash/{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteCashPayment(int id, CancellationToken ct) =>
        FromResult(await _paymentService.DeleteCashPaymentAsync(id, ct));

    [HttpGet("booking/{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetPaymentsByBooking(int id, CancellationToken ct) =>
        Ok(await _paymentService.GetPaymentsByBookingAsync(id, ct));

    [HttpPost("create")]
    [Authorize]
    public async Task<IActionResult> Create([FromBody] CreatePaymentDto dto, CancellationToken ct) =>
        FromResult(await _paymentService.CreatePaymentAsync(dto, ct));

    [HttpPost("book-guest")]
    [AllowAnonymous]
    public async Task<IActionResult> BookGuest([FromBody] GuestBookingDto dto, CancellationToken ct) =>
        FromResult(await _paymentService.BookGuestAsync(dto, ct));

    [HttpPost("book-and-pay")]
    [Authorize]
    public async Task<IActionResult> BookAndPay([FromBody] UserCreateBookingDto dto, CancellationToken ct)
    {
        var userId = TryGetUserId();
        if (userId is null)
            return Unauthorized();

        return FromResult(await _paymentService.BookAndPayAsync(userId.Value, dto, ct));
    }

    [HttpPost("webhook")]
    [AllowAnonymous]
    public async Task<IActionResult> Webhook(CancellationToken ct)
    {
        var body = await new StreamReader(Request.Body).ReadToEndAsync(ct);
        await _paymentService.HandleWebhookAsync(body, ct);
        return Ok();
    }
}