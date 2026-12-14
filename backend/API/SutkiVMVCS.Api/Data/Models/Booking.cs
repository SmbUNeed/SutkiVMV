using Microsoft.EntityFrameworkCore;
using SutkiVMVCS.Data;
using SutkiVMVCS.Domain.Enums;
using System.ComponentModel.DataAnnotations.Schema;

namespace SutkiVMVCS.Data.Models;

public class Booking
{
    public int Id { get; set; }
    public int ApartmentId { get; set; }
    public int ClientId { get; set; }
    public int Guests { get; set; } = 0;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    public DateTime CreatedAt { get; set; }

    public string PublicToken { get; set; } = "";

    [Precision(12, 2)]
    public decimal TotalPrice { get; set; }
    [Precision(12, 2)]
    public decimal BasePrice { get; set; }
    [Precision(12, 2)]
    public decimal DiscountAmount { get; set; }
    public string? DiscountReason { get; set; }
    public int? DiscountByAdminId { get; set; }
    [Precision(12, 2)]
    public decimal PrepaymentAmount { get; set; }
    public bool Prepaid { get; set; }
    public Apartment Apartment { get; set; } = null!;
    public Client Client { get; set; } = null!;
    public BookingStatus Status { get; set; } = BookingStatus.AwaitingPayment;
    public BookingSource Source { get; set; } = BookingSource.SiteGuest;

    public ICollection<Payment> Payments { get; set; } = [];

    [NotMapped]
    public decimal PaidAmount => Payments
        .Where(p => p.Status == PaymentStatus.Succeeded)
        .Sum(p => p.Paid);

    [NotMapped]
    public decimal RemainingAmount => Math.Max(0, TotalPrice - PaidAmount);

    [NotMapped]
    public bool IsFullyPaid => PaidAmount >= TotalPrice;
}
