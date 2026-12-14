using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SutkiVMVCS.Services.Shared;

namespace SutkiVMVCS.Controllers;

[Route("api/apartments/{aptId:int}/photos")]
[Authorize(Roles = "Admin")]
public class PhotosController : ApiControllerBase
{
    private readonly PhotoService _photoService;

    public PhotosController(PhotoService photoService) => _photoService = photoService;

    [HttpPost]
    public async Task<IActionResult> Upload(
        int aptId,
        CancellationToken ct,
        [FromForm] IFormFileCollection? files,
        [FromForm] int mainPhotoIndex = 0) =>
        FromResult(await _photoService.UploadAsync(aptId, files, mainPhotoIndex, ct));

    [HttpDelete("{photoId:int}")]
    public async Task<IActionResult> Delete(int aptId, int photoId, CancellationToken ct) =>
        FromResult(await _photoService.DeleteAsync(aptId, photoId, ct));

    [HttpPatch("{photoId:int}/set-main")]
    public async Task<IActionResult> SetMain(int aptId, int photoId, CancellationToken ct) =>
        FromResult(await _photoService.SetMainAsync(aptId, photoId, ct));
}