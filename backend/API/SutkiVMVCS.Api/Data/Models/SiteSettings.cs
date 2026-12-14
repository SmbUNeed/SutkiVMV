namespace SutkiVMVCS.Data.Models;

public class SiteSettings
{
    public int Id { get; set; } = 1;
    public string HeaderDescription { get; set; } = "";
    public int MinBookingDaysAhead { get; set; } = 0;
    public int MaxBookingRangeDays { get; set; } = 365;
    public decimal DefaultHourOverpayment { get; set; } = 0;
}