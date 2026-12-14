using Microsoft.EntityFrameworkCore;
using SutkiVMVCS.Data;
using SutkiVMVCS.Domain.Enums;

namespace SutkiVMVCS.Data.Models;

public class Payment
{
    public int Id { get; set; }
    public string? PaymentId { get; set; } = null;
    public int BookingId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime PaidAt { get; set; }
    [Precision(12, 2)]
    public decimal Paid { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public PaymentType Type { get; set; } = PaymentType.Full;
    public string? Url { get; set; } = null;

    public Booking Booking { get; set; } = null!;
}