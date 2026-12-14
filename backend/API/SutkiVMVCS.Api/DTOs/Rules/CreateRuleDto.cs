using System.ComponentModel.DataAnnotations;

namespace SutkiVMVCS.DTOs.Rules;

public class CreateRuleDto
{
    [Required] public string Icon { get; set; } = "";
    [Required] public string Text { get; set; } = "";
}