using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SutkiVMVCS.DTOs.Reviews;
using SutkiVMVCS.Services.Shared;

namespace SutkiVMVCS.Controllers;

[ApiController]
[Route("api/reviews")]
public class ReviewsController : ApiControllerBase
{
    private readonly ReviewService _reviewService;
    public ReviewsController(ReviewService reviewService) => _reviewService = reviewService;

    [HttpGet("all")]
    [Authorize(Roles = "Admin")]
    public async Task<IEnumerable<DetailReviewDto>> GetAllReviews(CancellationToken ct) =>
        await _reviewService.GetAllReviewsAsync(ct);

    [HttpPost]
    [Authorize]
    public async Task<object> CreateReview([FromBody] CreateReviewDto review, CancellationToken ct) =>
        FromResult(await _reviewService.CreateReviewByUserAsync(GetRequiredUserId(), review, ct));

    [HttpGet("apartment/{id:int}")]
    public async Task<IEnumerable<ReviewDto>> GetReviewsByApartment(int id, CancellationToken ct) =>
        await _reviewService.GetByApartmentAsync(TryGetUserId(), id, ct);
}
