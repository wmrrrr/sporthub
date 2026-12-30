namespace SportHub.Infrastructure.Payments;

/// <summary>
/// Імітація SDK стороннього банку (Adaptee). Має незручний для системи інтерфейс:
/// суми в копійках, коди відповіді замість винятків. Реальних списань не виконує.
/// </summary>
public class ExternalAcquiringClient
{
    public const int Success = 0;

    public (int Code, string TransactionId) MakePayment(long amountInKopecks, string currency, string orderInfo) =>
        amountInKopecks > 0 && currency == "UAH"
            ? (Success, $"TEST-{Guid.NewGuid():N}"[..17].ToUpperInvariant())
            : (100, "");

    public int ReversePayment(string transactionId, long amountInKopecks) =>
        transactionId.StartsWith("TEST-") && amountInKopecks > 0 ? Success : 200;
}
