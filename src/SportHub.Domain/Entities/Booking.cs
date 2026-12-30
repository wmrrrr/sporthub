using SportHub.Domain.Bookings.States;

namespace SportHub.Domain.Entities;

public class Booking
{
    public int Id { get; set; }
    public int UserId { get; internal set; }
    public User? User { get; internal set; }
    public int HallId { get; internal set; }
    public Hall? Hall { get; internal set; }
    /// <summary>Заповнено, якщо заброньовано місце в секції, а не весь зал.</summary>
    public int? SectionId { get; internal set; }
    public Section? Section { get; internal set; }
    public DateTime Start { get; internal set; }
    public DateTime End { get; internal set; }
    public ExtraServices Extras { get; internal set; }
    public decimal TotalPrice { get; internal set; }
    public string PriceDetails { get; internal set; } = "";
    public int PointsSpent { get; internal set; }
    public int PointsEarned { get; set; }
    public int? SubscriptionId { get; internal set; }
    public Subscription? Subscription { get; internal set; }
    public string? PaymentReference { get; internal set; }
    public bool ReminderSent { get; set; }
    public DateTime CreatedAt { get; internal set; }

    public BookingStatus Status { get; internal set; } = BookingStatus.Pending;

    public string Title => Section?.Name ?? Hall?.Name ?? "Бронювання";
    public bool IsActive => Status is BookingStatus.Pending or BookingStatus.Confirmed;

    // Патерн State: дозволеність дії визначає об'єкт поточного стану.
    private BookingState State => BookingState.For(Status);

    public void Confirm(string? paymentReference) => State.Confirm(this, paymentReference);
    public void Cancel(DateTime now) => State.Cancel(this, now);
    public void Complete(DateTime now) => State.Complete(this, now);
}
