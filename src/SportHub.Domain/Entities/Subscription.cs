namespace SportHub.Domain.Entities;

public class Subscription
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public SubscriptionType Type { get; set; }
    public decimal Price { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }
    /// <summary>null означає необмежену кількість відвідувань.</summary>
    public int? VisitsLeft { get; set; }
    public string PaymentReference { get; set; } = "";

    public bool CanBeUsedOn(DateTime date) =>
        ValidFrom.Date <= date.Date && date.Date <= ValidTo.Date && (VisitsLeft is null || VisitsLeft > 0);

    public void UseVisit(DateTime date)
    {
        if (!CanBeUsedOn(date)) throw new DomainException("Абонемент не діє на обрану дату або відвідування вичерпано.");
        if (VisitsLeft is not null) VisitsLeft--;
    }

    public void ReturnVisit()
    {
        if (VisitsLeft is not null) VisitsLeft++;
    }
}
