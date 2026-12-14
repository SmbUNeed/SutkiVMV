using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SutkiVMVCS.DTOs.WikiPlaces;
using SutkiVMVCS.Services.Shared;

namespace SutkiVMVCS.Controllers;

[Route("api/wiki-places")]
public class WikiPlacesController : ApiControllerBase
{
    private readonly WikiPlaceService _wikiPlaceService;

    public WikiPlacesController(WikiPlaceService wikiPlaceService) =>
        _wikiPlaceService = wikiPlaceService;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<WikiPlaceDto>>> GetAll(CancellationToken ct) =>
        Ok(await _wikiPlaceService.GetAllAsync(ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<WikiPlaceDto>> GetById(int id, CancellationToken ct) =>
        FromActionResult(await _wikiPlaceService.GetByIdAsync(id, ct));

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<WikiPlaceDto>> Create([FromBody] CreateWikiPlaceDto dto, CancellationToken ct) =>
        Ok(await _wikiPlaceService.CreateAsync(dto, ct));

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateWikiPlaceDto dto, CancellationToken ct) =>
        FromResult(await _wikiPlaceService.UpdateAsync(id, dto, ct));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        FromResult(await _wikiPlaceService.DeleteAsync(id, ct));

    [HttpPost("{id:int}/photo")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UploadPhoto(int id, [FromForm] IFormFile? file, CancellationToken ct) =>
        FromResult(await _wikiPlaceService.UploadPhotoAsync(id, file, ct));

    [HttpDelete("{id:int}/photo")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeletePhoto(int id, CancellationToken ct) =>
        FromResult(await _wikiPlaceService.DeletePhotoAsync(id, ct));
}