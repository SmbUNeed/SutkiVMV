using System.ComponentModel.DataAnnotations;

namespace SutkiVMVCS.DTOs.ApartmentReviews;

public class CreateApartmentReviewDto
{
    [Required] int Rating;
    [Required] int ApartmentId;
    string Comment = "";
}
