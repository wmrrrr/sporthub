using SportHub.Domain.Entities;

namespace SportHub.Domain.Pricing;

public record PriceLine(string Name, decimal Amount);

/// <summary>Патерн Decorator: спільний інтерфейс базової ціни та всіх її «обгорток».</summary>
public interface IPriceComponent
{
    decimal GetTotal();
    IEnumerable<PriceLine> GetLines();
}

public class BasePrice(string name, decimal amount) : IPriceComponent
{
    public decimal GetTotal() => amount;
    public IEnumerable<PriceLine> GetLines() => [new(name, amount)];
}

/// <summary>Базовий декоратор: додає до вкладеного компонента один рядок розрахунку.</summary>
public abstract class PriceDecorator(IPriceComponent inner) : IPriceComponent
{
    protected IPriceComponent Inner { get; } = inner;
    protected abstract PriceLine CreateLine();

    public decimal GetTotal() => Inner.GetTotal() + CreateLine().Amount;
    public IEnumerable<PriceLine> GetLines() => Inner.GetLines().Append(CreateLine());
}

public class ExtraServiceDecorator(IPriceComponent inner, string name, decimal price) : PriceDecorator(inner)
{
    protected override PriceLine CreateLine() => new(name, price);
}

public class CardDiscountDecorator(
    IPriceComponent inner, ICardPricingStrategy strategy, PricedService service, ClubSettings settings) : PriceDecorator(inner)
{
    protected override PriceLine CreateLine() =>
        new(strategy.DiscountName, -Math.Round(strategy.GetDiscount(Inner.GetTotal(), service, settings), 2));
}

public class PromotionDecorator(IPriceComponent inner, Promotion promotion) : PriceDecorator(inner)
{
    protected override PriceLine CreateLine() =>
        new($"Акція «{promotion.Title}»", -Math.Round(Inner.GetTotal() * promotion.DiscountPercent / 100, 2));
}

public class SubscriptionDecorator(IPriceComponent inner) : PriceDecorator(inner)
{
    protected override PriceLine CreateLine() => new("Оплачено абонементом", -Inner.GetTotal());
}

public class BonusPointsDecorator(IPriceComponent inner, int points) : PriceDecorator(inner)
{
    protected override PriceLine CreateLine() => new("Оплата бонусними балами", -points);
}
