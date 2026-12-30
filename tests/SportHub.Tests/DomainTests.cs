using SportHub.Domain;
using SportHub.Domain.Bookings;
using SportHub.Domain.Entities;
using SportHub.Domain.Pricing;
using SportHub.Domain.Subscriptions;

namespace SportHub.Tests;

public class PriceCalculatorTests
{
    private readonly PriceCalculator _calculator =
        new([new StandardCardStrategy(), new PremiumCardStrategy(), new CorporateCardStrategy()]);

    private static Hall HallOf(SportType sport) => new() { Sport = sport, PricePerHour = 500 };

    private PriceQuote Calculate(User user, SportType sport, ExtraServices extras = 0, Promotion? promo = null,
        bool subscription = false, bool points = false) =>
        _calculator.Calculate(new PriceRequest(HallOf(sport), null, 2, user, extras, promo, subscription, points), new ClubSettings());

    [Theory]
    [InlineData(CardType.Standard, SportType.Yoga, 1000)]
    [InlineData(CardType.Premium, SportType.Yoga, 900)]
    [InlineData(CardType.Premium, SportType.Swimming, 900)] // оренда всього басейну
    [InlineData(CardType.Corporate, SportType.Swimming, 850)]
    public void Card_strategy_defines_discount(CardType card, SportType sport, decimal expected) =>
        Assert.Equal(expected, Calculate(new User { Card = card }, sport).Total);

    [Fact]
    public void Premium_card_gives_free_pool_visit()
    {
        var section = new Section { Sport = SportType.Swimming, Price = 250 };
        var quote = _calculator.Calculate(new PriceRequest(HallOf(SportType.Swimming), section, 1,
            new User { Card = CardType.Premium }, 0, null, false, false), new ClubSettings());
        Assert.Equal(0, quote.Total);
    }

    [Fact]
    public void Decorators_are_applied_in_order()
    {
        var quote = Calculate(new User { Card = CardType.Premium }, SportType.Yoga,
            ExtraServices.Equipment | ExtraServices.Towel, new Promotion { Title = "Тест", DiscountPercent = 20 });

        // 1000 − 10% = 900; − 20% = 720; + 100 + 40 = 860.
        Assert.Equal(860, quote.Total);
        Assert.Equal(5, quote.Lines.Count);
        Assert.Equal(quote.Total, quote.Lines.Sum(l => l.Amount));
    }

    [Fact]
    public void Points_cover_at_most_half_of_price()
    {
        var user = new User();
        user.AddPoints(5000);
        var quote = Calculate(user, SportType.Yoga, points: true);
        Assert.Equal(500, quote.PointsSpent);
        Assert.Equal(500, quote.Total);
    }

    [Fact]
    public void Subscription_covers_base_price_but_not_extras() =>
        Assert.Equal(40, Calculate(new User(), SportType.Yoga, ExtraServices.Towel, subscription: true).Total);
}

public class BookingStateTests
{
    private static readonly DateTime Start = new(2026, 3, 3, 12, 0, 0);

    private static Booking NewBooking() => new BookingBuilder()
        .ForUser(new User()).InHall(new Hall()).At(Start, Start.AddHours(1))
        .WithPrice(new PriceQuote(100, [], 0)).Build(Start.AddDays(-1));

    [Fact]
    public void Paid_booking_can_be_completed_after_training()
    {
        var booking = NewBooking();
        booking.Confirm("TEST-1");
        Assert.Throws<DomainException>(() => booking.Complete(Start));
        booking.Complete(Start.AddHours(1));
        Assert.Equal(BookingStatus.Completed, booking.Status);
    }

    [Fact]
    public void Forbidden_transitions_throw()
    {
        var booking = NewBooking();
        Assert.Throws<DomainException>(() => booking.Complete(Start.AddDays(1)));
        booking.Cancel(Start.AddHours(-2));
        Assert.Throws<DomainException>(() => booking.Confirm("TEST-1"));
        Assert.Throws<DomainException>(() => booking.Cancel(Start.AddHours(-1)));
    }

    [Fact]
    public void Confirmed_booking_cannot_be_cancelled_after_start()
    {
        var booking = NewBooking();
        booking.Confirm("TEST-1");
        Assert.Throws<DomainException>(() => booking.Cancel(Start));
    }

    [Fact]
    public void Builder_rejects_incomplete_booking() =>
        Assert.Throws<InvalidOperationException>(() => new BookingBuilder().ForUser(new User()).Build(Start));
}

public class SubscriptionCreatorTests
{
    private static readonly DateTime Now = new(2026, 3, 2, 10, 0, 0);

    public static TheoryData<SubscriptionCreator, int?, CardType> Creators => new()
    {
        { new SingleSubscriptionCreator(), 1, CardType.Standard },
        { new MonthlySubscriptionCreator(), 12, CardType.Standard },
        { new CorporateSubscriptionCreator(), null, CardType.Corporate }
    };

    [Theory, MemberData(nameof(Creators))]
    public void Each_creator_issues_its_own_subscription(SubscriptionCreator creator, int? visits, CardType card)
    {
        var user = new User();
        var subscription = creator.Issue(user, Now, "TEST-1");
        Assert.Equal(creator.Type, subscription.Type);
        Assert.Equal(visits, subscription.VisitsLeft);
        Assert.Equal(card, user.Card);
        Assert.True(subscription.CanBeUsedOn(subscription.ValidTo));
        Assert.False(subscription.CanBeUsedOn(subscription.ValidTo.AddDays(1)));
    }

    [Fact]
    public void Single_visit_can_be_used_once()
    {
        var subscription = new SingleSubscriptionCreator().Issue(new User(), Now, "TEST-1");
        subscription.UseVisit(Now);
        Assert.Throws<DomainException>(() => subscription.UseVisit(Now));
    }
}
