using Microsoft.EntityFrameworkCore;
using SportHub.Application.Abstractions;
using SportHub.Domain;
using SportHub.Domain.Bookings;
using SportHub.Domain.Bookings.Validation;
using SportHub.Domain.Entities;
using SportHub.Domain.Events;
using SportHub.Domain.Pricing;

namespace SportHub.Application.Bookings;

/// <summary>
/// Патерн Facade. Приховує від контролерів узгоджену роботу перевірок,
/// розрахунку ціни, оплати, абонементів і подій.
/// </summary>
public class BookingFacade(
    IAppDbContext db,
    BookingValidationHandler validation,
    PriceCalculator calculator,
    IPaymentGateway payments,
    ClubEventPublisher events,
    TimeProvider clock)
{
    private record Draft(
        User User, Hall Hall, Section? Section, DateTime Start, DateTime End, PriceQuote Quote, Subscription? Subscription);

    public async Task<QuoteDto> QuoteAsync(int userId, BookingInput input, CancellationToken ct = default)
    {
        var quote = (await PrepareAsync(userId, input, ct)).Quote;
        return new QuoteDto(quote.Total, quote.Lines, quote.PointsSpent);
    }

    /// <summary>Резервує час. Транзакція не дає двом клієнтам зайняти той самий слот.</summary>
    public Task<BookingDto> CreateAsync(int userId, BookingInput input, CancellationToken ct = default) =>
        db.InTransactionAsync(async () =>
        {
            var draft = await PrepareAsync(userId, input, ct);

            var booking = new BookingBuilder()
                .ForUser(draft.User)
                .InHall(draft.Hall)
                .ForSection(draft.Section)
                .At(draft.Start, draft.End)
                .WithExtras(input.Extras)
                .PaidBySubscription(draft.Subscription)
                .WithPrice(draft.Quote)
                .Build(clock.Now());

            draft.User.SpendPoints(draft.Quote.PointsSpent);
            draft.Subscription?.UseVisit(draft.Start);

            db.Bookings.Add(booking);
            await db.SaveChangesAsync(ct);
            return BookingDto.From(booking);
        }, ct);

    public Task<BookingDto> PayAsync(int userId, int bookingId, CancellationToken ct = default) =>
        db.InTransactionAsync(async () =>
        {
            var booking = await FindAsync(bookingId, userId, ct);
            if (booking.Status != BookingStatus.Pending) throw new DomainException("Це бронювання не очікує оплати.");
            if (booking.Start <= clock.Now()) throw new DomainException("Час бронювання вже минув.");

            var reference = booking.TotalPrice > 0
                ? await payments.ChargeAsync(booking.TotalPrice, $"Бронювання №{booking.Id}", ct)
                : null;
            booking.Confirm(reference);
            await events.PublishAsync(new BookingConfirmed(booking), ct);
            await db.SaveChangesAsync(ct);
            return BookingDto.From(booking);
        }, ct);

    /// <param name="userId">null, якщо скасовує адміністратор або система.</param>
    public Task<BookingDto> CancelAsync(int? userId, int bookingId, CancellationToken ct = default) =>
        db.InTransactionAsync(async () =>
        {
            var booking = await FindAsync(bookingId, userId, ct);
            booking.Cancel(clock.Now());
            booking.Subscription?.ReturnVisit();
            if (booking.PaymentReference is not null)
                await payments.RefundAsync(booking.PaymentReference, booking.TotalPrice, ct);
            await events.PublishAsync(new BookingCancelled(booking), ct);
            await db.SaveChangesAsync(ct);
            return BookingDto.From(booking);
        }, ct);

    public async Task<List<BookingDto>> GetHistoryAsync(int? userId, CancellationToken ct = default)
    {
        var bookings = await WithDetails()
            .Where(b => userId == null || b.UserId == userId)
            .OrderByDescending(b => b.Start)
            .ToListAsync(ct);
        return bookings.Select(BookingDto.From).ToList();
    }

    private async Task<Draft> PrepareAsync(int userId, BookingInput input, CancellationToken ct)
    {
        if (input.HallId is null == input.SectionId is null)
            throw new DomainException("Оберіть зал або секцію.");

        var now = clock.Now();
        var start = input.Start.Kind == DateTimeKind.Utc ? input.Start.ToLocalTime() : input.Start;
        var user = await db.Users.FindAsync([userId], ct) ?? throw new NotFoundException("Користувача не знайдено.");
        var section = input.SectionId is null
            ? null
            : await db.Sections.Include(s => s.Slots).FirstOrDefaultAsync(s => s.Id == input.SectionId, ct)
              ?? throw new NotFoundException("Секцію не знайдено.");
        var hallId = section?.HallId ?? input.HallId;
        var hall = await db.Halls.Include(h => h.Center).Include(h => h.Sections).ThenInclude(s => s.Slots)
                       .FirstOrDefaultAsync(h => h.Id == hallId, ct)
                   ?? throw new NotFoundException("Зал не знайдено.");

        var hours = section?.Slots
            .FirstOrDefault(s => s.Day == start.DayOfWeek && s.StartHour == start.Hour)?.DurationHours ?? input.Hours;
        var end = start.AddHours(hours);
        var overlapping = await db.Bookings
            .Where(b => b.HallId == hall.Id && b.Start < end && start < b.End
                        && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed))
            .ToListAsync(ct);
        validation.Handle(new BookingRequestContext(user.Id, hall, section, start, end, now, overlapping));

        Subscription? subscription = null;
        if (input.UseSubscription)
        {
            if (section is null) throw new DomainException("Абонемент діє лише для занять у секціях.");
            subscription = (await db.Subscriptions.Where(s => s.UserId == userId).OrderBy(s => s.ValidTo).ToListAsync(ct))
                           .FirstOrDefault(s => s.CanBeUsedOn(start))
                           ?? throw new DomainException("Немає абонемента, що діє на обрану дату.");
        }

        var sport = section?.Sport ?? hall.Sport;
        var promotion = (await db.Promotions.ToListAsync(ct))
            .Where(p => p.AppliesTo(sport, now))
            .MaxBy(p => p.DiscountPercent);
        var settings = await db.Settings.SingleAsync(ct);
        var quote = calculator.Calculate(
            new PriceRequest(hall, section, hours, user, input.Extras, promotion, subscription is not null, input.UsePoints),
            settings);

        return new Draft(user, hall, section, start, end, quote, subscription);
    }

    private IQueryable<Booking> WithDetails() => db.Bookings
        .Include(b => b.User).Include(b => b.Section).Include(b => b.Subscription)
        .Include(b => b.Hall).ThenInclude(h => h!.Center);

    private async Task<Booking> FindAsync(int id, int? userId, CancellationToken ct) =>
        await WithDetails().FirstOrDefaultAsync(b => b.Id == id && (userId == null || b.UserId == userId), ct)
        ?? throw new NotFoundException("Бронювання не знайдено.");
}
