using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SportHub.Application.Abstractions;
using SportHub.Domain.Entities;

namespace SportHub.Application.Catalog;

/// <summary>Читання каталогу: зали, секції, тренери, акції та вільний час.</summary>
public class CatalogService(IAppDbContext db, TimeProvider clock)
{
    private const int DaysAhead = 14;

    public Task<List<CenterDto>> GetCentersAsync(CancellationToken ct) =>
        db.Centers.OrderBy(c => c.Name)
            .Select(c => new CenterDto(c.Id, c.Name, c.Address, c.OpenHour, c.CloseHour)).ToListAsync(ct);

    public Task<List<HallDto>> GetHallsAsync(SportType? sport, int? centerId, CancellationToken ct) =>
        db.Halls.Where(h => (sport == null || h.Sport == sport) && (centerId == null || h.CenterId == centerId))
            .OrderBy(h => h.Name)
            .Select(h => new HallDto(
                h.Id, h.CenterId, h.Center!.Name, h.Name, h.Sport, h.Capacity, h.PricePerHour, h.Description))
            .ToListAsync(ct);

    public Task<List<TrainerDto>> GetTrainersAsync(SportType? sport, CancellationToken ct) =>
        db.Trainers.Where(t => sport == null || t.Sport == sport).OrderBy(t => t.FullName)
            .Select(t => new TrainerDto(t.Id, t.FullName, t.Sport, t.ExperienceYears, t.Bio)).ToListAsync(ct);

    /// <summary>Секції рівня «будь-який» і віку «для всіх» підходять під кожен фільтр.</summary>
    public Task<List<SectionDto>> GetSectionsAsync(
        SportType? sport, SkillLevel? level, AgeCategory? age, CancellationToken ct) =>
        db.Sections
            .Where(s => (sport == null || s.Sport == sport)
                        && (level == null || s.Level == level || s.Level == SkillLevel.Any)
                        && (age == null || s.Age == age || s.Age == AgeCategory.Any))
            .OrderBy(s => s.Name)
            .Select(ToSectionDto).ToListAsync(ct);

    /// <summary>Погодинна зайнятість залу на обрану дату.</summary>
    public async Task<List<HourDto>> GetHallHoursAsync(int hallId, DateTime date, CancellationToken ct)
    {
        var hall = await LoadHallAsync(hallId, ct);
        var (day, next) = (date.Date, date.Date.AddDays(1));
        var bookings = await ActiveBookings(hallId, day, next).ToListAsync(ct);
        var slots = hall.Sections.SelectMany(s => s.Slots).ToList();
        var center = hall.Center!;

        return Enumerable.Range(center.OpenHour, center.CloseHour - center.OpenHour).Select(hour =>
        {
            var (start, end) = (day.AddHours(hour), day.AddHours(hour + 1));
            var busy = start <= clock.Now()
                       || bookings.Any(b => b.Start < end && start < b.End)
                       || slots.Any(s => s.Overlaps(start, end));
            return new HourDto(hour, !busy);
        }).ToList();
    }

    /// <summary>Найближчі заняття секції з кількістю вільних місць.</summary>
    public async Task<List<SessionDto>> GetSessionsAsync(int sectionId, CancellationToken ct)
    {
        var section = await db.Sections.Include(s => s.Slots).FirstOrDefaultAsync(s => s.Id == sectionId, ct)
                      ?? throw new NotFoundException("Секцію не знайдено.");
        var now = clock.Now();
        var bookings = await ActiveBookings(section.HallId, now.Date, now.Date.AddDays(DaysAhead + 1)).ToListAsync(ct);

        return Enumerable.Range(0, DaysAhead)
            .Select(offset => now.Date.AddDays(offset))
            .SelectMany(day => section.Slots.Where(s => s.Day == day.DayOfWeek)
                .Select(s => (Start: day.AddHours(s.StartHour), End: day.AddHours(s.StartHour + s.DurationHours))))
            .Where(s => s.Start > now)
            .OrderBy(s => s.Start)
            .Select(s =>
            {
                var hallTaken = bookings.Any(b => b.SectionId is null && b.Start < s.End && s.Start < b.End);
                var taken = bookings.Count(b => b.SectionId == sectionId && b.Start == s.Start);
                return new SessionDto(s.Start, s.End, hallTaken ? 0 : Math.Max(0, section.Capacity - taken));
            }).ToList();
    }

    public Task<List<PromotionDto>> GetPromotionsAsync(bool onlyActive, CancellationToken ct)
    {
        var today = clock.Now().Date;
        return db.Promotions.Where(p => !onlyActive || (p.ValidFrom <= today && p.ValidTo >= today))
            .OrderBy(p => p.ValidTo)
            .Select(p => new PromotionDto(p.Id, p.Title, p.Description, p.DiscountPercent, p.Sport, p.ValidFrom, p.ValidTo))
            .ToListAsync(ct);
    }

    /// <summary>Персональні пропозиції за улюбленими видами спорту клієнта.</summary>
    public async Task<OffersDto> GetOffersAsync(int userId, CancellationToken ct)
    {
        var user = await db.Users.FindAsync([userId], ct) ?? throw new NotFoundException("Користувача не знайдено.");
        var promotions = (await GetPromotionsAsync(true, ct))
            .Where(p => p.Sport is null || user.Preferences.Contains(p.Sport.Value)).ToList();
        var sections = (await GetSectionsAsync(null, null, null, ct))
            .Where(s => user.Preferences.Contains(s.Sport)).ToList();
        return new OffersDto(promotions, sections);
    }

    private static readonly Expression<Func<Section, SectionDto>> ToSectionDto = s => new SectionDto(
        s.Id, s.Name, s.Sport, s.Level, s.Age, s.Capacity, s.Price, s.Description,
        s.HallId, s.Hall!.Name, s.Hall.Center!.Name, s.TrainerId, s.Trainer!.FullName,
        s.Slots.OrderBy(x => x.Day).ThenBy(x => x.StartHour)
            .Select(x => new SlotDto(x.Day, x.StartHour, x.DurationHours)).ToList());

    private IQueryable<Booking> ActiveBookings(int hallId, DateTime from, DateTime to) =>
        db.Bookings.Where(b => b.HallId == hallId && b.Start < to && from < b.End
                               && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed));

    private async Task<Hall> LoadHallAsync(int id, CancellationToken ct) =>
        await db.Halls.Include(h => h.Center).Include(h => h.Sections).ThenInclude(s => s.Slots)
            .FirstOrDefaultAsync(h => h.Id == id, ct) ?? throw new NotFoundException("Зал не знайдено.");
}
