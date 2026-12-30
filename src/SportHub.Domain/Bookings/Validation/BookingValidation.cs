using SportHub.Domain.Entities;

namespace SportHub.Domain.Bookings.Validation;

/// <summary>Усі дані, потрібні для перевірки запиту на бронювання.</summary>
/// <param name="Overlapping">Активні бронювання цього залу, що перетинаються з обраним часом.</param>
public record BookingRequestContext(
    int UserId,
    Hall Hall,
    Section? Section,
    DateTime Start,
    DateTime End,
    DateTime Now,
    IReadOnlyList<Booking> Overlapping);

/// <summary>
/// Патерн Chain of Responsibility. Кожна ланка перевіряє одне правило
/// і передає запит далі або перериває ланцюжок винятком.
/// </summary>
public abstract class BookingValidationHandler
{
    private BookingValidationHandler? _next;

    public BookingValidationHandler SetNext(BookingValidationHandler next) => _next = next;

    public void Handle(BookingRequestContext context)
    {
        Check(context);
        _next?.Handle(context);
    }

    protected abstract void Check(BookingRequestContext context);

    /// <summary>Збирає стандартний ланцюжок перевірок.</summary>
    public static BookingValidationHandler CreateDefault()
    {
        var first = new TimeValidationHandler();
        first.SetNext(new WorkingHoursHandler())
            .SetNext(new SectionScheduleHandler())
            .SetNext(new HallAvailabilityHandler())
            .SetNext(new SectionCapacityHandler());
        return first;
    }
}

public class TimeValidationHandler : BookingValidationHandler
{
    protected override void Check(BookingRequestContext c)
    {
        if (c.Start <= c.Now) throw new DomainException("Оберіть час у майбутньому.");
        if (c.Start > c.Now.AddDays(60)) throw new DomainException("Бронювати можна не більше ніж на 60 днів наперед.");
        if (c.Start.TimeOfDay.Ticks % TimeSpan.TicksPerHour != 0) throw new DomainException("Бронювання починається рівно о певній годині.");
        if (c.End <= c.Start || c.End - c.Start > TimeSpan.FromHours(4)) throw new DomainException("Тривалість має бути від 1 до 4 годин.");
    }
}

public class WorkingHoursHandler : BookingValidationHandler
{
    protected override void Check(BookingRequestContext c)
    {
        var center = c.Hall.Center ?? throw new InvalidOperationException("Центр не завантажено.");
        var day = c.Start.Date;
        if (c.Start < day.AddHours(center.OpenHour) || c.End > day.AddHours(center.CloseHour))
            throw new DomainException($"Центр працює з {center.OpenHour}:00 до {center.CloseHour}:00.");
    }
}

public class SectionScheduleHandler : BookingValidationHandler
{
    protected override void Check(BookingRequestContext c)
    {
        if (c.Section is null) return;
        var matches = c.Section.Slots.Any(s =>
            s.Day == c.Start.DayOfWeek && s.StartHour == c.Start.Hour && c.End == c.Start.AddHours(s.DurationHours));
        if (!matches) throw new DomainException("За розкладом секція в цей час не проводиться.");
    }
}

public class HallAvailabilityHandler : BookingValidationHandler
{
    protected override void Check(BookingRequestContext c)
    {
        if (c.Overlapping.Any(b => b.SectionId is null))
            throw new DomainException("Зал на цей час уже заброньовано.");
        if (c.Section is null && c.Hall.Sections.SelectMany(s => s.Slots).Any(s => s.Overlaps(c.Start, c.End)))
            throw new DomainException("У цей час у залі проходить заняття секції.");
    }
}

public class SectionCapacityHandler : BookingValidationHandler
{
    protected override void Check(BookingRequestContext c)
    {
        if (c.Section is null) return;
        var sameSession = c.Overlapping.Where(b => b.SectionId == c.Section.Id && b.Start == c.Start).ToList();
        if (sameSession.Any(b => b.UserId == c.UserId)) throw new DomainException("Ви вже записані на це заняття.");
        if (sameSession.Count >= c.Section.Capacity) throw new DomainException("На це заняття вільних місць немає.");
    }
}
