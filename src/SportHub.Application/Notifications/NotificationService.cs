using Microsoft.EntityFrameworkCore;
using SportHub.Application.Abstractions;
using SportHub.Domain.Entities;

namespace SportHub.Application.Notifications;

public class NotificationService(IAppDbContext db)
{
    public Task<List<Notification>> GetAsync(int userId, CancellationToken ct) =>
        db.Notifications.Where(n => n.UserId == userId).OrderByDescending(n => n.Id).Take(100).ToListAsync(ct);

    public async Task MarkAllReadAsync(int userId, CancellationToken ct)
    {
        await foreach (var n in db.Notifications.Where(n => n.UserId == userId && !n.IsRead).AsAsyncEnumerable().WithCancellation(ct))
            n.IsRead = true;
        await db.SaveChangesAsync(ct);
    }
}
