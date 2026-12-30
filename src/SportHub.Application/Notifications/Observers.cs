using Microsoft.EntityFrameworkCore;
using SportHub.Application.Abstractions;
using SportHub.Domain.Entities;
using SportHub.Domain.Events;
using SportHub.Domain.Notifications;
using SportHub.Domain.Pricing;

namespace SportHub.Application.Notifications;

/// <summary>Спостерігач, що нараховує та повертає бонусні бали.</summary>
public class LoyaltyObserver(IAppDbContext db, PriceCalculator calculator, TimeProvider clock) : IClubEventObserver
{
    private const int MinPointsPerBooking = 5;

    public async Task OnEventAsync(ClubEvent clubEvent, CancellationToken ct)
    {
        switch (clubEvent)
        {
            case BookingConfirmed { Booking: var booking }:
                var user = booking.User!;
                var settings = await db.Settings.SingleAsync(ct);
                var points = calculator.StrategyFor(user.Card).GetBonusPoints(booking.TotalPrice, settings);
                booking.PointsEarned = Math.Max(MinPointsPerBooking, points);
                user.AddPoints(booking.PointsEarned);
                db.Notifications.Add(new BonusTemplate(booking.PointsEarned, user.BonusPoints).Create(user, clock.Now()));
                break;

            case BookingCancelled { Booking: var booking }:
                booking.User!.AddPoints(booking.PointsSpent);
                booking.User.RevokePoints(booking.PointsEarned);
                break;
        }
    }
}

/// <summary>Спостерігач, що створює сповіщення для клієнтів.</summary>
public class NotificationObserver(IAppDbContext db, TimeProvider clock) : IClubEventObserver
{
    public async Task OnEventAsync(ClubEvent clubEvent, CancellationToken ct)
    {
        switch (clubEvent)
        {
            case BookingConfirmed e: Send(new BookingConfirmedTemplate(e.Booking), e.Booking.User!); break;
            case BookingCancelled e: Send(new BookingCancelledTemplate(e.Booking), e.Booking.User!); break;
            case TrainingSoon e: Send(new ReminderTemplate(e.Booking), e.Booking.User!); break;
            case SectionAdded e: await BroadcastAsync(new NewSectionTemplate(e.Section), e.Section.Sport, ct); break;
            case PromotionAdded e: await BroadcastAsync(new PromotionTemplate(e.Promotion), e.Promotion.Sport, ct); break;
        }
    }

    private void Send(NotificationTemplate template, User user) =>
        db.Notifications.Add(template.Create(user, clock.Now()));

    /// <summary>Новини отримують клієнти, яким цікавий цей вид спорту або які не вказали вподобань.</summary>
    private async Task BroadcastAsync(NotificationTemplate template, SportType? sport, CancellationToken ct)
    {
        var clients = await db.Users.Where(u => u.Role == UserRole.Client).ToListAsync(ct);
        foreach (var user in clients.Where(u =>
                     sport is null || u.Preferences.Count == 0 || u.Preferences.Contains(sport.Value)))
            Send(template, user);
    }
}
