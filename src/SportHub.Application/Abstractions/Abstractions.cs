using Microsoft.EntityFrameworkCore;
using SportHub.Domain.Entities;

namespace SportHub.Application.Abstractions;

/// <summary>Абстракція бази даних: прикладний шар не залежить від конкретної СУБД (DIP).</summary>
public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<SportCenter> Centers { get; }
    DbSet<Hall> Halls { get; }
    DbSet<Trainer> Trainers { get; }
    DbSet<Section> Sections { get; }
    DbSet<ScheduleSlot> Slots { get; }
    DbSet<Booking> Bookings { get; }
    DbSet<Subscription> Subscriptions { get; }
    DbSet<Promotion> Promotions { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<ClubSettings> Settings { get; }

    Task<int> SaveChangesAsync(CancellationToken ct = default);

    /// <summary>Виконує дію в транзакції, що блокує паралельний запис.</summary>
    Task<T> InTransactionAsync<T>(Func<Task<T>> action, CancellationToken ct = default);
}

/// <summary>Платіжний шлюз, яким користується система (Target у патерні Adapter).</summary>
public interface IPaymentGateway
{
    /// <returns>Ідентифікатор платежу.</returns>
    Task<string> ChargeAsync(decimal amount, string description, CancellationToken ct = default);
    Task RefundAsync(string paymentReference, decimal amount, CancellationToken ct = default);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public class NotFoundException(string message) : Exception(message);

public static class ClockExtensions
{
    public static DateTime Now(this TimeProvider clock) => clock.GetLocalNow().DateTime;
}
