using Microsoft.EntityFrameworkCore;
using SportHub.Application.Abstractions;
using SportHub.Domain;
using SportHub.Domain.Entities;
using SportHub.Domain.Subscriptions;

namespace SportHub.Application.Users;

/// <summary>Купівля абонементів. Працює з абстрактним SubscriptionCreator і не знає конкретних типів (OCP).</summary>
public class SubscriptionService(
    IAppDbContext db, IEnumerable<SubscriptionCreator> creators, IPaymentGateway payments, TimeProvider clock)
{
    public List<PlanDto> GetPlans() =>
        creators.Select(c => new PlanDto(c.Type, c.Name, c.Description, c.Price)).ToList();

    public async Task<List<SubscriptionDto>> GetAsync(int userId, CancellationToken ct) =>
        (await db.Subscriptions.Where(s => s.UserId == userId).OrderByDescending(s => s.Id).ToListAsync(ct))
        .Select(ToDto).ToList();

    public Task<SubscriptionDto> BuyAsync(int userId, SubscriptionType type, CancellationToken ct) =>
        db.InTransactionAsync(async () =>
        {
            var creator = CreatorFor(type);
            var user = await db.Users.FindAsync([userId], ct) ?? throw new NotFoundException("Користувача не знайдено.");
            var reference = await payments.ChargeAsync(creator.Price, $"Абонемент «{creator.Name}»", ct);
            var subscription = creator.Issue(user, clock.Now(), reference);
            db.Subscriptions.Add(subscription);
            await db.SaveChangesAsync(ct);
            return ToDto(subscription);
        }, ct);

    private SubscriptionCreator CreatorFor(SubscriptionType type) =>
        creators.FirstOrDefault(c => c.Type == type) ?? throw new DomainException("Невідомий тип абонемента.");

    private SubscriptionDto ToDto(Subscription s) => new(
        s.Id, s.Type, CreatorFor(s.Type).Name, s.Price, s.ValidFrom, s.ValidTo, s.VisitsLeft, s.CanBeUsedOn(clock.Now()));
}
