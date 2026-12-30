using SportHub.Domain.Entities;

namespace SportHub.Domain.Pricing;

public record PriceRequest(
    Hall Hall,
    Section? Section,
    int Hours,
    User User,
    ExtraServices Extras,
    Promotion? Promotion,
    bool UseSubscription,
    bool UsePoints);

public record PriceQuote(decimal Total, IReadOnlyList<PriceLine> Lines, int PointsSpent);

/// <summary>Обирає стратегію картки та збирає ланцюжок декораторів ціни.</summary>
public class PriceCalculator(IEnumerable<ICardPricingStrategy> strategies)
{
    public static readonly IReadOnlyDictionary<ExtraServices, (string Name, decimal Price)> ExtraPrices =
        new Dictionary<ExtraServices, (string, decimal)>
        {
            [ExtraServices.Equipment] = ("Оренда інвентарю", 100),
            [ExtraServices.Towel] = ("Рушник", 40),
            [ExtraServices.PersonalTrainer] = ("Персональний тренер", 300)
        };

    private readonly Dictionary<CardType, ICardPricingStrategy> _strategies = strategies.ToDictionary(s => s.Card);

    public ICardPricingStrategy StrategyFor(CardType card) => _strategies[card];

    public PriceQuote Calculate(PriceRequest r, ClubSettings settings)
    {
        var service = new PricedService(r.Section?.Sport ?? r.Hall.Sport, r.Section is null);
        IPriceComponent price = r.Section is null
            ? new BasePrice($"Оренда залу, {r.Hours} год", r.Hall.PricePerHour * r.Hours)
            : new BasePrice("Місце в секції", r.Section.Price);

        if (r.UseSubscription)
        {
            price = new SubscriptionDecorator(price);
        }
        else
        {
            if (r.User.Card != CardType.Standard)
                price = new CardDiscountDecorator(price, StrategyFor(r.User.Card), service, settings);
            if (r.Promotion is not null && price.GetTotal() > 0)
                price = new PromotionDecorator(price, r.Promotion);
        }

        foreach (var (kind, extra) in ExtraPrices)
            if (r.Extras.HasFlag(kind))
                price = new ExtraServiceDecorator(price, extra.Name, extra.Price);

        var points = 0;
        if (r.UsePoints)
        {
            points = Math.Min(r.User.BonusPoints, (int)(price.GetTotal() * settings.MaxPointsPercent / 100));
            if (points > 0) price = new BonusPointsDecorator(price, points);
        }

        return new PriceQuote(price.GetTotal(), price.GetLines().ToList(), points);
    }
}
