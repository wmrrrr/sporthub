using SportHub.Domain.Entities;

namespace SportHub.Domain.Subscriptions;

/// <summary>
/// Патерн Factory Method. Спільна логіка оформлення — у базовому класі,
/// а сам абонемент створює підклас у методі <see cref="CreateSubscription"/>.
/// </summary>
public abstract class SubscriptionCreator
{
    public abstract SubscriptionType Type { get; }
    public abstract string Name { get; }
    public abstract string Description { get; }
    public abstract decimal Price { get; }

    /// <summary>Картка, яку клієнт отримує разом з абонементом.</summary>
    public virtual CardType? GrantedCard => null;

    protected abstract Subscription CreateSubscription(DateTime today);

    public Subscription Issue(User user, DateTime now, string paymentReference)
    {
        var subscription = CreateSubscription(now.Date);
        subscription.Type = Type;
        subscription.Price = Price;
        subscription.ValidFrom = now.Date;
        subscription.User = user;
        subscription.UserId = user.Id;
        subscription.PaymentReference = paymentReference;
        if (GrantedCard is { } card) user.Card = card;
        return subscription;
    }
}

public class SingleSubscriptionCreator : SubscriptionCreator
{
    public override SubscriptionType Type => SubscriptionType.Single;
    public override string Name => "Разовий";
    public override string Description => "Одне заняття в будь-якій секції протягом 30 днів";
    public override decimal Price => 180;
    protected override Subscription CreateSubscription(DateTime today) =>
        new() { ValidTo = today.AddDays(30), VisitsLeft = 1 };
}

public class MonthlySubscriptionCreator : SubscriptionCreator
{
    public override SubscriptionType Type => SubscriptionType.Monthly;
    public override string Name => "Місячний";
    public override string Description => "12 занять у секціях протягом місяця";
    public override decimal Price => 1500;
    protected override Subscription CreateSubscription(DateTime today) =>
        new() { ValidTo = today.AddMonths(1), VisitsLeft = 12 };
}

public class CorporateSubscriptionCreator : SubscriptionCreator
{
    public override SubscriptionType Type => SubscriptionType.Corporate;
    public override string Name => "Корпоративний";
    public override string Description => "Необмежені заняття на рік і корпоративна картка";
    public override decimal Price => 12000;
    public override CardType? GrantedCard => CardType.Corporate;
    protected override Subscription CreateSubscription(DateTime today) =>
        new() { ValidTo = today.AddYears(1), VisitsLeft = null };
}
