namespace SutkiVMVCS.Data.Models;

public class PriceRule
{
    public int Id { get; set; }
    public int? ApartmentId { get; set; } // null = на все квартиры
    public string Label { get; set; } = "";
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; } // null = одна дата
    public bool IsRecurringYearly { get; set; }
    public decimal? Multiplier { get; set; } // 2.0 = цена x2
    public decimal? FixedMarkup { get; set; } // добавка к цене за ночь
}