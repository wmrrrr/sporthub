using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SportHub.Application.Abstractions;
using SportHub.Domain.Entities;

namespace SportHub.Application.Statistics;

public record NamedValue(string Name, decimal Value);
public record StatisticsDto(
    int Clients, int ActiveBookings, decimal BookingRevenue, decimal SubscriptionRevenue,
    IReadOnlyList<NamedValue> BookingsBySport, IReadOnlyList<NamedValue> ClientsByCard);

public record SettingsInput(
    [Range(0, 100)] int StandardBonusPercent, [Range(0, 100)] int PremiumBonusPercent,
    [Range(0, 100)] int PremiumDiscountPercent, [Range(0, 100)] int CorporateDiscountPercent,
    [Range(0, 100)] int MaxPointsPercent, [Range(0, 100000)] decimal PremiumCardPrice,
    [Range(1, 168)] int ReminderHours, [Range(5, 1440)] int PaymentTimeoutMinutes);

/// <summary>Статистика та налаштування для адміністратора.</summary>
public class StatisticsService(IAppDbContext db)
{
    public async Task<StatisticsDto> GetAsync(CancellationToken ct)
    {
        var clients = await db.Users.Where(u => u.Role == UserRole.Client).ToListAsync(ct);
        var bookings = await db.Bookings.Include(b => b.Hall)
            .Where(b => b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Completed).ToListAsync(ct);
        var subscriptions = await db.Subscriptions.Select(s => s.Price).ToListAsync(ct);

        return new StatisticsDto(
            clients.Count,
            bookings.Count(b => b.IsActive),
            bookings.Sum(b => b.TotalPrice),
            subscriptions.Sum(),
            bookings.GroupBy(b => b.Hall!.Sport).OrderByDescending(g => g.Count())
                .Select(g => new NamedValue(g.Key.ToString(), g.Count())).ToList(),
            clients.GroupBy(c => c.Card).OrderBy(g => g.Key)
                .Select(g => new NamedValue(g.Key.ToString(), g.Count())).ToList());
    }

    public Task<ClubSettings> GetSettingsAsync(CancellationToken ct) => db.Settings.SingleAsync(ct);

    public async Task<ClubSettings> UpdateSettingsAsync(SettingsInput input, CancellationToken ct)
    {
        var s = await db.Settings.SingleAsync(ct);
        (s.StandardBonusPercent, s.PremiumBonusPercent) = (input.StandardBonusPercent, input.PremiumBonusPercent);
        (s.PremiumDiscountPercent, s.CorporateDiscountPercent) = (input.PremiumDiscountPercent, input.CorporateDiscountPercent);
        (s.MaxPointsPercent, s.PremiumCardPrice) = (input.MaxPointsPercent, input.PremiumCardPrice);
        (s.ReminderHours, s.PaymentTimeoutMinutes) = (input.ReminderHours, input.PaymentTimeoutMinutes);
        await db.SaveChangesAsync(ct);
        return s;
    }
}
