using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SutkiVMVCS.DTOs.Clients;
using SutkiVMVCS.Services.Shared;

namespace SutkiVMVCS.Controllers;

[Authorize(Roles = "Admin")]
[Route("api/clients")]
public class ClientsController : ApiControllerBase
{
    private readonly ClientService _clientService;

    public ClientsController(ClientService clientService) => _clientService = clientService;

    [HttpPut("{id:int}/reset-password")]
    public async Task<IActionResult> ResetPassword(int id, CancellationToken ct) =>
        FromResult(await _clientService.ResetPasswordAsync(id, ct));

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ClientDto>>> GetAll(CancellationToken ct) =>
        Ok(await _clientService.GetAllAsync(ct));

    [HttpGet("search")]
    public async Task<ActionResult<IEnumerable<ClientDto>>> Search([FromQuery] string? q, CancellationToken ct) =>
        Ok(await _clientService.SearchAsync(q, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ClientDto>> GetById(int id, CancellationToken ct) =>
        FromActionResult(await _clientService.GetByIdAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<ClientDto>> Create([FromBody] CreateClientDto dto, CancellationToken ct) =>
        Ok(await _clientService.CreateAsync(dto, ct));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] CreateClientDto updated, CancellationToken ct) =>
        FromResult(await _clientService.UpdateAsync(id, updated, ct));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        FromResult(await _clientService.DeleteAsync(id, ct));
}