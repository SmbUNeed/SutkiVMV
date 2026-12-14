using SutkiVMVCS.DTOs.Bookings;

namespace SutkiVMVCS.DTOs.Apartments;

public class ApartmentShortDto
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string AdminTag { get; set; } = "";
    public List<BusyPeriodDto> BusyDates { get; set; } = new List<BusyPeriodDto>();
}