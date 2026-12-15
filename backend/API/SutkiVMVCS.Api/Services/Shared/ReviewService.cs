using Microsoft.EntityFrameworkCore;
using SutkiVMVCS.Data;
using SutkiVMVCS.Data.Models;
using SutkiVMVCS.DTOs.Reviews;
using SutkiVMVCS.Mappers;
using SutkiVMVCS.Services.Messaging;

namespace SutkiVMVCS.Services.Shared
{
    public class ReviewService
    {
        private readonly AppDbContext _context;
        private readonly NotificationDispatchService _notifications;

        public ReviewService(AppDbContext context, NotificationDispatchService notifications)
        {
            _context = context;
            _notifications = notifications;
        }

        public async Task<List<DetailReviewDto>> GetAllReviewsAsync(CancellationToken ct = default)
        {
            var reviews = await _context.Reviews
                .AsNoTracking()
                .Include(r => r.Client)
                .Include(r => r.Apartment)
                .OrderByDescending(r => r.Date)
                .ToListAsync(ct);

            return reviews.Select(r => r.ToDetailDto()).ToList();
        }

        public async Task<List<ReviewDto>> GetByApartmentAsync(int? userId, int apartmentId, CancellationToken ct = default)
        {
            int? clientId = null;

            if (userId.HasValue)
            {
                clientId = await _context.Clients
                    .AsNoTracking()
                    .Where(c => c.UserId == userId.Value)
                    .Select(c => (int?)c.Id)
                    .FirstOrDefaultAsync(ct);
            }

            var reviews = await _context.Reviews
                .AsNoTracking()
                .Where(r => r.ApartmentId == apartmentId)
                .Where(r => !r.Hidden || (clientId.HasValue && r.ClientId == clientId.Value))
                .Include(r => r.Client)
                .OrderByDescending(r => r.Date)
                .ToListAsync(ct);

            return reviews.Select(r => r.ToDto()).ToList();
        }

        public async Task<ServiceResult<object>> CreateReviewByUserAsync(int userId, CreateReviewDto dto, CancellationToken ct = default)
        {
            var client = await _context.Clients
                .FirstOrDefaultAsync(c => c.UserId == userId, ct);
            if (client == null)
                return ServiceResult<object>.Fail("Пользователь не найден", 404);

            if (dto.Rating > 5 || dto.Rating < 1)
                return ServiceResult<object>.Fail("Отзыв должен иметь оценку от 1 до 5", 400);

            var apartment = await _context.Apartments
                .FirstOrDefaultAsync(a => a.Id == dto.ApartmentId && !a.IsDeleted, ct);
            if (apartment == null)
                return ServiceResult<object>.Fail("Квартира не найдена", 404);

            bool alreadyReviewed = await _context.Reviews
                .AnyAsync(r => r.ClientId == client.Id && r.ApartmentId == dto.ApartmentId, ct);

            if (alreadyReviewed)
                return ServiceResult<object>.Fail("Отзыв на один и тот же объект можно оставить только один раз", 400);

            var review = new Review
            {
                ApartmentId = dto.ApartmentId,
                Apartment = apartment,
                ClientId = client.Id,
                Client = client,
                Rating = dto.Rating,
                Comment = dto.Comment.Trim(),
                Date = DateTime.UtcNow
            };

            try
            {
                await _context.Reviews.AddAsync(review, ct);
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex)
            {
                Console.WriteLine($"[DATABASE ERROR] {ex.InnerException?.Message ?? ex.Message}");
                return ServiceResult<object>.Fail("Не удалось сохранить отзыв в базе данных", 500);
            }

            await _notifications.NotifyNewReviewAsync(review, ct);

            return ServiceResult<object>.Ok(new { review.Id }, 201);
        }
    }
}
