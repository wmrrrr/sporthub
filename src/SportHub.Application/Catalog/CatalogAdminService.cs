using Microsoft.EntityFrameworkCore;
using SportHub.Application.Abstractions;
using SportHub.Domain;
using SportHub.Domain.Entities;
using SportHub.Domain.Events;

namespace SportHub.Application.Catalog;

/// <summary>Керування сутностями каталогу. Якщо id дорівнює null, запис створюється, інакше оновлюється.</summary>
public class CatalogAdminService(IAppDbContext db, ClubEventPublisher events)
{
    public async Task<int> SaveCenterAsync(int? id, CenterInput input, CancellationToken ct)
    {
        if (input.OpenHour >= input.CloseHour) throw new DomainException("Час відкриття має бути раніше за час закриття.");
        var center = await GetOrAddAsync(db.Centers, id, ct);
        (center.Name, center.Address, center.OpenHour, center.CloseHour) =
            (input.Name, input.Address, input.OpenHour, input.CloseHour);
        await db.SaveChangesAsync(ct);
        return center.Id;
    }

    public async Task<int> SaveHallAsync(int? id, HallInput input, CancellationToken ct)
    {
        if (!await db.Centers.AnyAsync(c => c.Id == input.CenterId, ct)) throw new DomainException("Оберіть спортивний центр.");
        var hall = await GetOrAddAsync(db.Halls, id, ct);
        (hall.CenterId, hall.Name, hall.Sport, hall.Capacity, hall.PricePerHour, hall.Description) =
            (input.CenterId, input.Name, input.Sport, input.Capacity, input.PricePerHour, input.Description ?? "");
        await db.SaveChangesAsync(ct);
        return hall.Id;
    }

    public async Task<int> SaveTrainerAsync(int? id, TrainerInput input, CancellationToken ct)
    {
        var trainer = await GetOrAddAsync(db.Trainers, id, ct);
        (trainer.FullName, trainer.Sport, trainer.ExperienceYears, trainer.Bio) =
            (input.FullName, input.Sport, input.ExperienceYears, input.Bio ?? "");
        await db.SaveChangesAsync(ct);
        return trainer.Id;
    }

    public async Task<int> SaveSectionAsync(int? id, SectionInput input, CancellationToken ct)
    {
        var hall = await db.Halls.Include(h => h.Center).Include(h => h.Sections).ThenInclude(s => s.Slots)
                       .FirstOrDefaultAsync(h => h.Id == input.HallId, ct)
                   ?? throw new DomainException("Оберіть зал.");
        if (!await db.Trainers.AnyAsync(t => t.Id == input.TrainerId, ct)) throw new DomainException("Оберіть тренера.");
        if (input.Capacity > hall.Capacity) throw new DomainException($"Місткість залу – {hall.Capacity} осіб.");
        EnsureScheduleIsFree(hall, id, input.Slots);

        var section = await GetOrAddAsync(db.Sections, id, ct);
        await db.Slots.Where(s => s.SectionId == section.Id && id != null).LoadAsync(ct);
        (section.HallId, section.TrainerId, section.Name, section.Sport, section.Level, section.Age) =
            (hall.Id, input.TrainerId, input.Name, hall.Sport, input.Level, input.Age);
        (section.Capacity, section.Price, section.Description) = (input.Capacity, input.Price, input.Description ?? "");
        section.Slots.Clear();
        section.Slots.AddRange(input.Slots.Select(s =>
            new ScheduleSlot { Day = s.Day, StartHour = s.StartHour, DurationHours = s.DurationHours }));

        if (id is null) await events.PublishAsync(new SectionAdded(section), ct);
        await db.SaveChangesAsync(ct);
        return section.Id;
    }

    public async Task<int> SavePromotionAsync(int? id, PromotionInput input, CancellationToken ct)
    {
        if (input.ValidFrom.Date > input.ValidTo.Date) throw new DomainException("Дата початку пізніша за дату завершення.");
        var promotion = await GetOrAddAsync(db.Promotions, id, ct);
        (promotion.Title, promotion.Description, promotion.DiscountPercent, promotion.Sport) =
            (input.Title, input.Description ?? "", input.DiscountPercent, input.Sport);
        (promotion.ValidFrom, promotion.ValidTo) = (input.ValidFrom.Date, input.ValidTo.Date);
        if (id is null) await events.PublishAsync(new PromotionAdded(promotion), ct);
        await db.SaveChangesAsync(ct);
        return promotion.Id;
    }

    public Task DeleteCenterAsync(int id, CancellationToken ct) => DeleteAsync(db.Centers, id, ct);
    public Task DeleteHallAsync(int id, CancellationToken ct) => DeleteAsync(db.Halls, id, ct);
    public Task DeleteTrainerAsync(int id, CancellationToken ct) => DeleteAsync(db.Trainers, id, ct);
    public Task DeleteSectionAsync(int id, CancellationToken ct) => DeleteAsync(db.Sections, id, ct);
    public Task DeletePromotionAsync(int id, CancellationToken ct) => DeleteAsync(db.Promotions, id, ct);

    private static void EnsureScheduleIsFree(Hall hall, int? sectionId, List<SlotDto> slots)
    {
        var center = hall.Center!;
        if (slots.Any(s => s.StartHour < center.OpenHour || s.StartHour + s.DurationHours > center.CloseHour))
            throw new DomainException($"Центр працює з {center.OpenHour}:00 до {center.CloseHour}:00.");

        var others = hall.Sections.Where(s => s.Id != sectionId).SelectMany(s => s.Slots)
            .Select(s => new SlotDto(s.Day, s.StartHour, s.DurationHours)).ToList();
        for (var i = 0; i < slots.Count; i++)
            if (others.Concat(slots.Skip(i + 1)).Any(o => Overlap(o, slots[i])))
                throw new DomainException("Розклад перетинається з іншим заняттям у цьому залі.");
    }

    private static bool Overlap(SlotDto a, SlotDto b) =>
        a.Day == b.Day && a.StartHour < b.StartHour + b.DurationHours && b.StartHour < a.StartHour + a.DurationHours;

    private static async Task<T> GetOrAddAsync<T>(DbSet<T> set, int? id, CancellationToken ct) where T : class, new()
    {
        if (id is not null) return await set.FindAsync([id.Value], ct) ?? throw new NotFoundException("Запис не знайдено.");
        var entity = new T();
        set.Add(entity);
        return entity;
    }

    private async Task DeleteAsync<T>(DbSet<T> set, int id, CancellationToken ct) where T : class
    {
        set.Remove(await set.FindAsync([id], ct) ?? throw new NotFoundException("Запис не знайдено."));
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new DomainException("Запис використовується в інших даних, тому видалити його неможливо.");
        }
    }
}
