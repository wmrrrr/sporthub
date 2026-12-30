using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SportHub.Application.Bookings;
using SportHub.Domain.Entities;
using SportHub.Infrastructure;
using SportHub.Infrastructure.Persistence;

namespace SportHub.Tests;

public class FakeClock(DateTime now) : TimeProvider
{
    public DateTime Current { get; set; } = now;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    public override DateTimeOffset GetUtcNow() => new(Current, TimeSpan.Zero);
}

/// <summary>Повна система з реальними сервісами та SQLite в пам'яті.</summary>
public sealed class TestClub : IDisposable
{
    // Понеділок, 10:00.
    public static readonly DateTime Monday = new(2026, 3, 2, 10, 0, 0);

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly ServiceProvider _provider;

    public FakeClock Clock { get; } = new(Monday);

    private TestClub()
    {
        _connection.Open();
        var services = new ServiceCollection();
        services.AddSportHub("Data Source=:memory:");
        services.AddDbContext<AppDbContext>(o => o.UseSqlite(_connection));
        services.AddSingleton<DbContextOptions<AppDbContext>>(
            new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        services.AddSingleton<TimeProvider>(Clock);
        _provider = services.BuildServiceProvider();
    }

    public static async Task<TestClub> CreateAsync()
    {
        var club = new TestClub();
        await club.RunAsync<DbSeeder>(s => s.SeedAsync());
        await club.RunAsync<AppDbContext>(async db =>
        {
            db.Promotions.RemoveRange(db.Promotions);
            await db.SaveChangesAsync();
        });
        return club;
    }

    /// <summary>Кожен виклик працює в окремому scope, як окремий HTTP-запит.</summary>
    public async Task<T> RunAsync<TService, T>(Func<TService, Task<T>> action) where TService : notnull
    {
        using var scope = _provider.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<TService>());
    }

    public Task RunAsync<TService>(Func<TService, Task> action) where TService : notnull =>
        RunAsync<TService, bool>(async s => { await action(s); return true; });

    public Task<User> ClientAsync() =>
        RunAsync<AppDbContext, User>(db => db.Users.SingleAsync(u => u.Email == DbSeeder.ClientEmail));

    public Task<int> HallIdAsync(SportType sport) =>
        RunAsync<AppDbContext, int>(db => db.Halls.Where(h => h.Sport == sport).Select(h => h.Id).FirstAsync());

    public Task<int> SectionIdAsync(string name) =>
        RunAsync<AppDbContext, int>(db => db.Sections.Where(s => s.Name == name).Select(s => s.Id).SingleAsync());

    public Task<BookingDto> BookAsync(int userId, BookingInput input) =>
        RunAsync<BookingFacade, BookingDto>(f => f.CreateAsync(userId, input));

    public void Dispose()
    {
        _provider.Dispose();
        _connection.Dispose();
    }
}
