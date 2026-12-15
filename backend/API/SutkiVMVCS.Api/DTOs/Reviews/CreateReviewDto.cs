using System.ComponentModel.DataAnnotations;

namespace SutkiVMVCS.DTOs.Reviews;

public class CreateReviewDto
{
    [Required] public int Rating;
    [Required] public int ApartmentId;
    public string Comment = "";
}
