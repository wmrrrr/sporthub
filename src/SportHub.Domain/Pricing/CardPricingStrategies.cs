using SportHub.Domain.Entities;

namespace SportHub.Domain.Pricing;

/// <summary>Послуга, для якої рахується знижка: місце в секції або оренда всього залу.</summary>
public record PricedService(SportType Sport, bool IsWholeHall);

/// <summary>Патерн Strategy: тарифні правила картки клієнта.</summary>
public interface ICardPricingStrategy
{
    CardType Card { get; }
    string DiscountName { get; }
    decimal GetDiscount(decimal amount, PricedService service, ClubSettings settings);
    int GetBonusPoints(decimal paid, ClubSettings settings);
}

public class StandardCardStrategy : ICardPricingStrategy
{
    public CardType Card => CardType.Standard;
    public string DiscountName => "Стандартна картка";
    public decimal GetDiscount(decimal amount, PricedService service, ClubSettings settings) => 0;
    public int GetBonusPoints(decimal paid, ClubSettings s) => (int)(paid * s.StandardBonusPercent / 100);
}

/// <summary>Преміум: безкоштовне відвідування басейну (крім оренди цілком), знижка на решту послуг і підвищені бали.</summary>
public class PremiumCardStrategy : ICardPricingStrategy
{
    public CardType Card => CardType.Premium;
    public string DiscountName => "Знижка преміум-картки";
    public decimal GetDiscount(decimal amount, PricedService service, ClubSettings s) =>
        service is { Sport: SportType.Swimming, IsWholeHall: false } ? amount : amount * s.PremiumDiscountPercent / 100;
    public int GetBonusPoints(decimal paid, ClubSettings s) => (int)(paid * s.PremiumBonusPercent / 100);
}

public class CorporateCardStrategy : ICardPricingStrategy
{
    public CardType Card => CardType.Corporate;
    public string DiscountName => "Знижка корпоративної картки";
    public decimal GetDiscount(decimal amount, PricedService service, ClubSettings s) =>
        amount * s.CorporateDiscountPercent / 100;
    public int GetBonusPoints(decimal paid, ClubSettings s) => (int)(paid * s.StandardBonusPercent / 100);
}
