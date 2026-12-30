using Microsoft.EntityFrameworkCore;
using SportHub.Application.Abstractions;
using SportHub.Domain.Entities;

namespace SportHub.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<SportCenter> Centers => Set<SportCenter>();
    public DbSet<Hall> Halls => Set<Hall>();
    public DbSet<Trainer> Trainers => Set<Trainer>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<ScheduleSlot> Slots => Set<ScheduleSlot>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<Promotion> Promotions => Set<Promotion>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<ClubSettings> Settings => Set<ClubSettings>();

    public async Task<T> InTransactionAsync<T>(Func<Task<T>> action, CancellationToken ct = default)
    {
        // У SQLite транзакція одразу бере блокування запису (BEGIN IMMEDIATE).
        await using var transaction = await Database.BeginTransactionAsync(ct);
        var result = await action();
        await transaction.CommitAsync(ct);
        return result;
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // Переліки зберігаються текстом, щоб дані в БД були зрозумілими.
        builder.Properties<SportType>().HaveConversion<string>();
        builder.Properties<SkillLevel>().HaveConversion<string>();
        builder.Properties<AgeCategory>().HaveConversion<string>();
        builder.Properties<UserRole>().HaveConversion<string>();
        builder.Properties<CardType>().HaveConversion<string>();
        builder.Properties<BookingStatus>().HaveConversion<string>();
        builder.Properties<SubscriptionType>().HaveConversion<string>();
        builder.Properties<NotificationType>().HaveConversion<string>();
        builder.Properties<ExtraServices>().HaveConversion<string>();
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<User>().HasIndex(u => u.Email).IsUnique();
        model.Entity<Booking>().HasIndex(b => new { b.HallId, b.Start });
        model.Entity<Notification>().HasOne<User>().WithMany().HasForeignKey(n => n.UserId);

        // Записи, на які посилаються інші дані, видаляти не можна.
        foreach (var key in model.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            key.DeleteBehavior = DeleteBehavior.Restrict;
        model.Entity<Section>().HasMany(s => s.Slots).WithOne().HasForeignKey(s => s.SectionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
