namespace SutkiVMVCS.Data.Models;

public class ApartmentRule
{
    public int ApartmentId { get; set; }
    public int RuleId { get; set; }

    public Apartment Apartment { get; set; } = null!;
    public Rule Rule { get; set; } = null!;
}