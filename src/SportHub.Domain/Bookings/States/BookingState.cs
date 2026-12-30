using SportHub.Domain.Entities;

namespace SportHub.Domain.Bookings.States;

/// <summary>
/// Патерн State. Базовий клас забороняє всі переходи,
/// а конкретні стани перевизначають лише дозволені.
/// </summary>
public abstract class BookingState
{
    protected abstract string Name { get; }

    public static BookingState For(BookingStatus status) => status switch
    {
        BookingStatus.Pending => new PendingState(),
        BookingStatus.Confirmed => new ConfirmedState(),
        BookingStatus.Completed => new CompletedState(),
        BookingStatus.Cancelled => new CancelledState(),
        _ => throw new ArgumentOutOfRangeException(nameof(status))
    };

    public virtual void Confirm(Booking booking, string? paymentReference) => throw Forbidden("підтвердити");
    public virtual void Cancel(Booking booking, DateTime now) => throw Forbidden("скасувати");
    public virtual void Complete(Booking booking, DateTime now) => throw Forbidden("завершити");

    private DomainException Forbidden(string action) =>
        new($"Неможливо {action} бронювання у стані «{Name}».");
}

public sealed class PendingState : BookingState
{
    protected override string Name => "Очікує оплати";

    public override void Confirm(Booking booking, string? paymentReference)
    {
        booking.PaymentReference = paymentReference;
        booking.Status = BookingStatus.Confirmed;
    }

    public override void Cancel(Booking booking, DateTime now) => booking.Status = BookingStatus.Cancelled;
}

public sealed class ConfirmedState : BookingState
{
    protected override string Name => "Підтверджено";

    public override void Cancel(Booking booking, DateTime now)
    {
        if (now >= booking.Start) throw new DomainException("Тренування вже почалося, скасувати його неможливо.");
        booking.Status = BookingStatus.Cancelled;
    }

    public override void Complete(Booking booking, DateTime now)
    {
        if (now < booking.End) throw new DomainException("Тренування ще не закінчилося.");
        booking.Status = BookingStatus.Completed;
    }
}

public sealed class CompletedState : BookingState
{
    protected override string Name => "Завершено";
}

public sealed class CancelledState : BookingState
{
    protected override string Name => "Скасовано";
}
