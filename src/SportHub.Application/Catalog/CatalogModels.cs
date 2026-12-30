using System.ComponentModel.DataAnnotations;
using SportHub.Domain.Entities;

namespace SportHub.Application.Catalog;

public record CenterDto(int Id, string Name, string Address, int OpenHour, int CloseHour);

public record HallDto(
    int Id, int CenterId, string CenterName, string Name, SportType Sport, int Capacity, decimal PricePerHour, string Description);

public record TrainerDto(int Id, string FullName, SportType Sport, int ExperienceYears, string Bio);

public record SlotDto(DayOfWeek Day, [Range(0, 23)] int StartHour, [Range(1, 4)] int DurationHours);

public record SectionDto(
    int Id, string Name, SportType Sport, SkillLevel Level, AgeCategory Age, int Capacity, decimal Price, string Description,
    int HallId, string HallName, string CenterName, int TrainerId, string TrainerName, IReadOnlyList<SlotDto> Slots);

public record SessionDto(DateTime Start, DateTime End, int FreePlaces);
public record HourDto(int Hour, bool IsFree);
public record PromotionDto(
    int Id, string Title, string Description, int DiscountPercent, SportType? Sport, DateTime ValidFrom, DateTime ValidTo);
public record OffersDto(IReadOnlyList<PromotionDto> Promotions, IReadOnlyList<SectionDto> Sections);

public record CenterInput(
    [Required, StringLength(100)] string Name, [Required, StringLength(200)] string Address,
    [Range(0, 23)] int OpenHour, [Range(1, 24)] int CloseHour);

public record HallInput(
    int CenterId, [Required, StringLength(100)] string Name, SportType Sport, [Range(1, 1000)] int Capacity,
    [Range(0, 100000)] decimal PricePerHour, [StringLength(500)] string? Description);

public record TrainerInput(
    [Required, StringLength(100)] string FullName, SportType Sport, [Range(0, 60)] int ExperienceYears,
    [StringLength(500)] string? Bio);

public record SectionInput(
    int HallId, int TrainerId, [Required, StringLength(100)] string Name, SkillLevel Level, AgeCategory Age,
    [Range(1, 1000)] int Capacity, [Range(0, 100000)] decimal Price, [StringLength(500)] string? Description,
    [Required, MinLength(1)] List<SlotDto> Slots);

public record PromotionInput(
    [Required, StringLength(100)] string Title, [StringLength(500)] string? Description,
    [Range(1, 100)] int DiscountPercent, SportType? Sport, DateTime ValidFrom, DateTime ValidTo);
