using Microsoft.EntityFrameworkCore;
using SportHub.Application.Abstractions;
using SportHub.Domain.Entities;
using SportHub.Domain.Events;

namespace SportHub.Application.Bookings;

/// <summary>Регулярне обслуговування: нагадування, завершення минулих і скасування неоплачених бронювань.</summary>
public class BookingMaintenanceService(
    IAppDbContext db, BookingFacade bookings, ClubEventPublisher events, TimeProvider clock)
{
    public async Task RunAsync(CancellationToken ct = default)
    {
        var now = clock.Now();
        var settings = await db.Settings.SingleAsync(ct);

        var createdBefore = now.AddMinutes(-settings.PaymentTimeoutMinutes);
        var unpaid = await db.Bookings
            .Where(b => b.Status == BookingStatus.Pending && (b.CreatedAt < createdBefore || b.Start <= now))
            .Select(b => b.Id).ToListAsync(ct);
        foreach (var id in unpaid) await bookings.CancelAsync(null, id, ct);

        var finished = await db.Bookings
            .Where(b => b.Status == BookingStatus.Confirmed && b.End <= now).ToListAsync(ct);
        foreach (var booking in finished) booking.Complete(now);

        var remindUntil = now.AddHours(settings.ReminderHours);
        var upcoming = await db.Bookings.Include(b => b.User).Include(b => b.Hall).Include(b => b.Section)
            .Where(b => b.Status == BookingStatus.Confirmed && !b.ReminderSent && b.Start > now && b.Start <= remindUntil)
            .ToListAsync(ct);
        foreach (var booking in upcoming)
        {
            booking.ReminderSent = true;
            await events.PublishAsync(new TrainingSoon(booking), ct);
        }

        await db.SaveChangesAsync(ct);
    }
}
