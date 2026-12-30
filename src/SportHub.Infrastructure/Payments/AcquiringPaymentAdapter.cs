using SportHub.Application.Abstractions;
using SportHub.Domain;

namespace SportHub.Infrastructure.Payments;

/// <summary>Патерн Adapter: узгоджує клієнт банку з інтерфейсом IPaymentGateway.</summary>
public class AcquiringPaymentAdapter(ExternalAcquiringClient client) : IPaymentGateway
{
    public Task<string> ChargeAsync(decimal amount, string description, CancellationToken ct = default)
    {
        var (code, transactionId) = client.MakePayment(ToKopecks(amount), "UAH", description);
        if (code != ExternalAcquiringClient.Success) throw new DomainException($"Банк відхилив оплату (код {code}).");
        return Task.FromResult(transactionId);
    }

    public Task RefundAsync(string paymentReference, decimal amount, CancellationToken ct = default)
    {
        var code = client.ReversePayment(paymentReference, ToKopecks(amount));
        if (code != ExternalAcquiringClient.Success) throw new DomainException($"Банк відхилив повернення (код {code}).");
        return Task.CompletedTask;
    }

    private static long ToKopecks(decimal amount) => (long)Math.Round(amount * 100);
}
