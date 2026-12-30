namespace SportHub.Domain.Entities;

/// <summary>Спортивний центр мережі.</summary>
public class SportCenter
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public int OpenHour { get; set; } = 8;
    public int CloseHour { get; set; } = 22;
    public List<Hall> Halls { get; set; } = [];
}

/// <summary>Зал, який можна орендувати цілком.</summary>
public class Hall
{
    public int Id { get; set; }
    public int CenterId { get; set; }
    public SportCenter? Center { get; set; }
    public string Name { get; set; } = "";
    public SportType Sport { get; set; }
    public int Capacity { get; set; }
    public decimal PricePerHour { get; set; }
    public string Description { get; set; } = "";
    public List<Section> Sections { get; set; } = [];
}

public class Trainer
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public SportType Sport { get; set; }
    public int ExperienceYears { get; set; }
    public string Bio { get; set; } = "";
}

/// <summary>Групова секція з тижневим розкладом; бронюється одне місце на занятті.</summary>
public class Section
{
    public int Id { get; set; }
    public int HallId { get; set; }
    public Hall? Hall { get; set; }
    public int TrainerId { get; set; }
    public Trainer? Trainer { get; set; }
    public string Name { get; set; } = "";
    public SportType Sport { get; set; }
    public SkillLevel Level { get; set; }
    public AgeCategory Age { get; set; }
    public int Capacity { get; set; }
    public decimal Price { get; set; }
    public string Description { get; set; } = "";
    public List<ScheduleSlot> Slots { get; set; } = [];
}

/// <summary>Щотижневе заняття секції.</summary>
public class ScheduleSlot
{
    public int Id { get; set; }
    public int SectionId { get; set; }
    public DayOfWeek Day { get; set; }
    public int StartHour { get; set; }
    public int DurationHours { get; set; } = 1;

    public bool Overlaps(DateTime start, DateTime end)
    {
        if (start.DayOfWeek != Day) return false;
        var slotStart = start.Date.AddHours(StartHour);
        return slotStart < end && start < slotStart.AddHours(DurationHours);
    }
}

public class Promotion
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public int DiscountPercent { get; set; }
    /// <summary>Якщо не задано, акція діє для всіх видів спорту.</summary>
    public SportType? Sport { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }

    public bool AppliesTo(SportType sport, DateTime date) =>
        (Sport is null || Sport == sport) && ValidFrom.Date <= date.Date && date.Date <= ValidTo.Date;
}
