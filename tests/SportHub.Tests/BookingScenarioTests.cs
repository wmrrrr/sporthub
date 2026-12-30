using Microsoft.EntityFrameworkCore;
using SportHub.Application.Abstractions;
using SportHub.Application.Bookings;
using SportHub.Application.Catalog;
using SportHub.Application.Users;
using SportHub.Domain;
using SportHub.Domain.Entities;
using SportHub.Infrastructure.Persistence;

namespace SportHub.Tests;

public class BookingScenarioTests : IAsyncLifetime
{
    private TestClub _club = null!;
    private User _client = null!;

    public async Task InitializeAsync()
    {
        _club = await TestClub.CreateAsync();
        _client = await _club.ClientAsync();
    }

    public Task DisposeAsync()
    {
        _club.Dispose();
        return Task.CompletedTask;
    }

    private static DateTime Tomorrow(int hour) => TestClub.Monday.Date.AddDays(1).AddHours(hour);
    private Task<BookingDto> PayAsync(int id) => _club.RunAsync<BookingFacade, BookingDto>(f => f.PayAsync(_client.Id, id));

    private Task<int> RegisterAsync(string email) => _club.RunAsync<UserService, int>(async s =>
        (await s.RegisterAsync(new RegisterInput("Інший Клієнт", email, "Password1", null), default)).Id);

    [Fact]
    public async Task Payment_confirms_booking_accrues_points_and_notifies()
    {
        var booking = await _club.BookAsync(_client.Id, new(await _club.HallIdAsync(SportType.Tennis), null, Tomorrow(12), 2));
        Assert.Equal(BookingStatus.Pending, booking.Status);

        var paid = await PayAsync(booking.Id);

        Assert.Equal(BookingStatus.Confirmed, paid.Status);
        Assert.Equal(1000, paid.TotalPrice);
        Assert.Equal(50, (await _club.ClientAsync()).BonusPoints);
        var types = await _club.RunAsync<AppDbContext, List<NotificationType>>(
            db => db.Notifications.Where(n => n.UserId == _client.Id).Select(n => n.Type).ToListAsync());
        Assert.Contains(NotificationType.Booking, types);
        Assert.Contains(NotificationType.Bonus, types);
        await Assert.ThrowsAsync<DomainException>(() => PayAsync(booking.Id));
    }

    [Fact]
    public async Task Hall_cannot_be_booked_twice_until_cancelled()
    {
        var input = new BookingInput(await _club.HallIdAsync(SportType.Tennis), null, Tomorrow(12), 2);
        var booking = await _club.BookAsync(_client.Id, input);
        var overlapping = input with { Start = Tomorrow(13) };
        await Assert.ThrowsAsync<DomainException>(() => _club.BookAsync(_client.Id, overlapping));

        await _club.RunAsync<BookingFacade>(f => f.CancelAsync(_client.Id, booking.Id));
        await _club.BookAsync(_client.Id, overlapping);
    }

    [Theory]
    [InlineData(-30, 1)] // у минулому
    [InlineData(6, 1)]   // центр зачинено
    [InlineData(21, 3)]  // після закриття
    [InlineData(18, 1)]  // заняття секції
    public async Task Invalid_time_is_rejected(int hour, int hours)
    {
        var hall = await _club.HallIdAsync(SportType.Fitness);
        await Assert.ThrowsAsync<DomainException>(() => _club.BookAsync(_client.Id, new(hall, null, Tomorrow(hour), hours)));
    }

    [Fact]
    public async Task Section_accepts_only_scheduled_time_and_limited_clients()
    {
        var section = await _club.SectionIdAsync("Ранкова йога");
        await _club.RunAsync<AppDbContext>(async db =>
        {
            (await db.Sections.FindAsync(section))!.Capacity = 1;
            await db.SaveChangesAsync();
        });
        await Assert.ThrowsAsync<DomainException>(() => _club.BookAsync(_client.Id, new(null, section, Tomorrow(11))));

        await _club.BookAsync(_client.Id, new(null, section, Tomorrow(9)));
        var other = await RegisterAsync("other@sporthub.test");
        await Assert.ThrowsAsync<DomainException>(() => _club.BookAsync(other, new(null, section, Tomorrow(9))));
        var sessions = await _club.RunAsync<CatalogService, List<SessionDto>>(c => c.GetSessionsAsync(section, default));
        Assert.Equal(0, sessions.Single(s => s.Start == Tomorrow(9)).FreePlaces);
    }

    [Fact]
    public async Task Subscription_visit_is_used_and_returned()
    {
        await _club.RunAsync<SubscriptionService>(s => s.BuyAsync(_client.Id, SubscriptionType.Monthly, default));
        var section = await _club.SectionIdAsync("Ранкова йога");
        Task<int?> VisitsAsync() => _club.RunAsync<AppDbContext, int?>(db => db.Subscriptions.Select(s => s.VisitsLeft).SingleAsync());

        var booking = await _club.BookAsync(_client.Id, new(null, section, Tomorrow(9), UseSubscription: true));
        Assert.Equal(0, booking.TotalPrice);
        Assert.Equal(11, await VisitsAsync());

        await PayAsync(booking.Id);
        await _club.RunAsync<BookingFacade>(f => f.CancelAsync(_client.Id, booking.Id));
        Assert.Equal(12, await VisitsAsync());
        Assert.Equal(0, (await _club.ClientAsync()).BonusPoints);
    }

    [Fact]
    public async Task Client_cannot_manage_foreign_booking()
    {
        var booking = await _club.BookAsync(_client.Id, new(await _club.HallIdAsync(SportType.Tennis), null, Tomorrow(12)));
        var other = await RegisterAsync("other@sporthub.test");
        await Assert.ThrowsAsync<NotFoundException>(
            () => _club.RunAsync<BookingFacade, BookingDto>(f => f.CancelAsync(other, booking.Id)));
    }

    [Fact]
    public async Task Maintenance_reminds_once_completes_and_expires()
    {
        var hall = await _club.HallIdAsync(SportType.Tennis);
        var paid = await _club.BookAsync(_client.Id, new(hall, null, Tomorrow(9)));
        await PayAsync(paid.Id);
        var unpaid = await _club.BookAsync(_client.Id, new(hall, null, Tomorrow(15)));

        _club.Clock.Current = TestClub.Monday.AddHours(1);
        await _club.RunAsync<BookingMaintenanceService>(m => m.RunAsync());
        await _club.RunAsync<BookingMaintenanceService>(m => m.RunAsync());
        Assert.Equal(1, await _club.RunAsync<AppDbContext, int>(
            db => db.Notifications.CountAsync(n => n.Type == NotificationType.Reminder)));

        _club.Clock.Current = Tomorrow(10);
        await _club.RunAsync<BookingMaintenanceService>(m => m.RunAsync());
        var history = await _club.RunAsync<BookingFacade, List<BookingDto>>(f => f.GetHistoryAsync(_client.Id));
        Assert.Equal(BookingStatus.Completed, history.Single(b => b.Id == paid.Id).Status);
        Assert.Equal(BookingStatus.Cancelled, history.Single(b => b.Id == unpaid.Id).Status);
    }

    [Fact]
    public async Task Admin_adds_section_and_interested_clients_are_notified()
    {
        var hall = await _club.HallIdAsync(SportType.Yoga);
        var trainer = await _club.RunAsync<AppDbContext, int>(db => db.Trainers.Select(t => t.Id).FirstAsync());
        SectionInput Input(int hour) => new(hall, trainer, "Стретчинг", SkillLevel.Any, AgeCategory.Any, 10, 150, null,
            [new SlotDto(DayOfWeek.Tuesday, hour, 1)]);

        await Assert.ThrowsAsync<DomainException>(
            () => _club.RunAsync<CatalogAdminService, int>(a => a.SaveSectionAsync(null, Input(9), default)));
        var id = await _club.RunAsync<CatalogAdminService, int>(a => a.SaveSectionAsync(null, Input(12), default));
        await _club.RunAsync<CatalogAdminService, int>(a => a.SaveSectionAsync(id, Input(13), default));

        var sections = await _club.RunAsync<CatalogService, List<SectionDto>>(c => c.GetSectionsAsync(null, null, null, default));
        Assert.Equal(13, Assert.Single(sections.Single(s => s.Id == id).Slots).StartHour);
        Assert.Equal(1, await _club.RunAsync<AppDbContext, int>(db => db.Notifications.CountAsync(n => n.Type == NotificationType.News)));
    }

    [Fact]
    public async Task Hall_with_bookings_cannot_be_deleted()
    {
        var hall = await _club.HallIdAsync(SportType.Tennis);
        await _club.BookAsync(_client.Id, new(hall, null, Tomorrow(12)));
        await Assert.ThrowsAsync<DomainException>(() => _club.RunAsync<CatalogAdminService>(a => a.DeleteHallAsync(hall, default)));
    }
}
