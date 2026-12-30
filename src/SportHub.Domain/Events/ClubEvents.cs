using SportHub.Domain.Entities;

namespace SportHub.Domain.Events;

public abstract record ClubEvent;
public record BookingConfirmed(Booking Booking) : ClubEvent;
public record BookingCancelled(Booking Booking) : ClubEvent;
public record TrainingSoon(Booking Booking) : ClubEvent;
public record SectionAdded(Section Section) : ClubEvent;
public record PromotionAdded(Promotion Promotion) : ClubEvent;

/// <summary>Патерн Observer: спостерігач за подіями клубу.</summary>
public interface IClubEventObserver
{
    Task OnEventAsync(ClubEvent clubEvent, CancellationToken ct);
}

/// <summary>Патерн Observer: суб'єкт, який повідомляє всіх підписаних спостерігачів.</summary>
public class ClubEventPublisher
{
    private readonly List<IClubEventObserver> _observers = [];

    public ClubEventPublisher(IEnumerable<IClubEventObserver> observers)
    {
        foreach (var observer in observers) Subscribe(observer);
    }

    public void Subscribe(IClubEventObserver observer) => _observers.Add(observer);
    public void Unsubscribe(IClubEventObserver observer) => _observers.Remove(observer);

    public async Task PublishAsync(ClubEvent clubEvent, CancellationToken ct = default)
    {
        foreach (var observer in _observers.ToList()) await observer.OnEventAsync(clubEvent, ct);
    }
}
