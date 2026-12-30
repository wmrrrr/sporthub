using SportHub.Domain.Entities;
using SportHub.Domain.Pricing;

namespace SportHub.Domain.Bookings;

/// <summary>Патерн Builder: покроково збирає бронювання і не дає створити неповний об'єкт.</summary>
public class BookingBuilder
{
    private readonly Booking _booking = new();
    private bool _priced;

    public BookingBuilder ForUser(User user)
    {
        _booking.User = user;
        _booking.UserId = user.Id;
        return this;
    }

    public BookingBuilder InHall(Hall hall)
    {
        _booking.Hall = hall;
        _booking.HallId = hall.Id;
        return this;
    }

    public BookingBuilder ForSection(Section? section)
    {
        _booking.Section = section;
        _booking.SectionId = section?.Id;
        return this;
    }

    public BookingBuilder At(DateTime start, DateTime end)
    {
        _booking.Start = start;
        _booking.End = end;
        return this;
    }

    public BookingBuilder WithExtras(ExtraServices extras)
    {
        _booking.Extras = extras;
        return this;
    }

    public BookingBuilder PaidBySubscription(Subscription? subscription)
    {
        _booking.Subscription = subscription;
        _booking.SubscriptionId = subscription?.Id;
        return this;
    }

    public BookingBuilder WithPrice(PriceQuote quote)
    {
        _booking.TotalPrice = quote.Total;
        _booking.PointsSpent = quote.PointsSpent;
        _booking.PriceDetails = string.Join("; ", quote.Lines.Select(l => $"{l.Name}: {l.Amount:0.00} грн"));
        _priced = true;
        return this;
    }

    public Booking Build(DateTime now)
    {
        if (_booking.User is null) throw new InvalidOperationException("Не вказано клієнта.");
        if (_booking.Hall is null) throw new InvalidOperationException("Не вказано зал.");
        if (_booking.Start >= _booking.End) throw new InvalidOperationException("Не вказано час.");
        if (!_priced) throw new InvalidOperationException("Не розраховано вартість.");
        _booking.CreatedAt = now;
        return _booking;
    }
}
