namespace SutkiVMVCS.Data.Models;

public class Rule
{
    public int Id { get; set; }
    public string Icon { get; set; } = "";
    public string Text { get; set; } = "";

    public ICollection<ApartmentRule> Apartments { get; set; } = new List<ApartmentRule>();
}
