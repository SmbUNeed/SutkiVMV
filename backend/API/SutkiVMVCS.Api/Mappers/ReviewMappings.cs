using SutkiVMVCS.Data.Models;
using SutkiVMVCS.DTOs.Reviews;

namespace SutkiVMVCS.Mappers
{
    public static class ReviewMappings
    {
        public static DetailReviewDto ToDetailDto(this Review review) => new()
        {
            Id = review.Id,
            ApartmentId = review.ApartmentId,
            ClientId = review.ClientId,
            Rating = review.Rating,
            Comment = review.Comment,
            Date = review.Date,
            Apartment = review.Apartment,
            Client = review.Client,
        };

        public static ReviewDto ToDto(this Review review) => new()
        {
            Id = review.Id,
            ClientName = review.Client.FullName,
            Rating = review.Rating,
            Comment = review.Comment,
            Date = review.Date
        };
    }
}
