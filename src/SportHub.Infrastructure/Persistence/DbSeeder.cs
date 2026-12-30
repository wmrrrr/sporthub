using Microsoft.EntityFrameworkCore;
using SportHub.Application.Abstractions;
using SportHub.Domain.Entities;

namespace SportHub.Infrastructure.Persistence;

/// <summary>Створює БД і демонстраційні дані під час першого запуску.</summary>
public class DbSeeder(AppDbContext db, IPasswordHasher hasher, TimeProvider clock)
{
    // Лише для локальної демонстрації.
    public const string AdminEmail = "admin@sporthub.test";
    public const string AdminPassword = "Admin123!";
    public const string ClientEmail = "client@sporthub.test";
    public const string ClientPassword = "Client123!";

    public async Task SeedAsync()
    {
        await db.Database.EnsureCreatedAsync();
        if (await db.Settings.AnyAsync()) return;

        db.Settings.Add(new ClubSettings());
        db.Users.AddRange(
            new User
            {
                FullName = "Адміністратор", Email = AdminEmail, Role = UserRole.Admin, PasswordHash = hasher.Hash(AdminPassword)
            },
            new User
            {
                FullName = "Марія Коваль", Email = ClientEmail, Phone = "+380670000000",
                PasswordHash = hasher.Hash(ClientPassword), Preferences = [SportType.Yoga, SportType.Swimming]
            });

        var center = new SportCenter { Name = "SportHub Центр", Address = "м. Львів, вул. Спортивна, 1", OpenHour = 8, CloseHour = 22 };
        var south = new SportCenter { Name = "SportHub Південь", Address = "м. Львів, вул. Тренувальна, 25", OpenHour = 7, CloseHour = 23 };

        Hall AddHall(SportCenter c, string name, SportType sport, int capacity, decimal price, string text)
        {
            var hall = new Hall { Center = c, Name = name, Sport = sport, Capacity = capacity, PricePerHour = price, Description = text };
            db.Halls.Add(hall);
            return hall;
        }

        var football = AddHall(south, "Футбольна арена", SportType.Football, 22, 900, "Критий майданчик зі штучним покриттям 40×20 м.");
        var yoga = AddHall(center, "Зал «Гармонія»", SportType.Yoga, 16, 350, "Тихий зал із килимками та м'яким світлом.");
        var fitness = AddHall(center, "Фітнес-студія", SportType.Fitness, 20, 450, "Степи, гантелі, дзеркала й аудіосистема.");
        var pool = AddHall(center, "Басейн 25 м", SportType.Swimming, 24, 1200, "Чотири доріжки, температура води 27 °C.");
        var basketball = AddHall(south, "Баскетбольний зал", SportType.Basketball, 20, 700, "Паркет і стандартна розмітка.");
        AddHall(south, "Тенісний корт", SportType.Tennis, 4, 500, "Закритий корт із покриттям «хард».");

        Trainer AddTrainer(string name, SportType sport, int years, string bio)
        {
            var trainer = new Trainer { FullName = name, Sport = sport, ExperienceYears = years, Bio = bio };
            db.Trainers.Add(trainer);
            return trainer;
        }

        var t1 = AddTrainer("Андрій Мельник", SportType.Football, 12, "Тренує дитячі та юнацькі команди.");
        var t2 = AddTrainer("Ірина Савчук", SportType.Yoga, 8, "Викладає хатха-йогу та пілатес.");
        var t3 = AddTrainer("Олег Бондар", SportType.Fitness, 6, "Спеціалізується на функціональних тренуваннях.");
        var t4 = AddTrainer("Наталія Гнатюк", SportType.Swimming, 10, "Навчає плавання дітей і дорослих.");
        var t5 = AddTrainer("Максим Левченко", SportType.Basketball, 9, "Готує аматорські команди до турнірів.");

        void AddSection(Hall hall, Trainer trainer, string name, SkillLevel level, AgeCategory age, int capacity, decimal price,
            string text, int hour, params DayOfWeek[] days) => db.Sections.Add(new Section
        {
            Hall = hall, Trainer = trainer, Name = name, Sport = hall.Sport, Level = level, Age = age, Capacity = capacity,
            Price = price, Description = text, Slots = days.Select(d => new ScheduleSlot { Day = d, StartHour = hour }).ToList()
        });

        AddSection(football, t1, "Футбол для дітей", SkillLevel.Beginner, AgeCategory.Kids, 18, 180,
            "Базова техніка та ігрові вправи.", 16, DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday);
        AddSection(yoga, t2, "Ранкова йога", SkillLevel.Any, AgeCategory.Any, 14, 200,
            "М'який початок дня для будь-якого рівня.", 9, DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Saturday);
        AddSection(yoga, t2, "Йога: поглиблений курс", SkillLevel.Advanced, AgeCategory.Adults, 10, 260,
            "Складні асани та дихальні практики.", 19, DayOfWeek.Monday, DayOfWeek.Thursday);
        AddSection(fitness, t3, "Функціональний фітнес", SkillLevel.Intermediate, AgeCategory.Adults, 16, 220,
            "Інтервальне тренування на всі групи м'язів.", 18, DayOfWeek.Tuesday, DayOfWeek.Thursday);
        AddSection(pool, t4, "Плавання для початківців", SkillLevel.Beginner, AgeCategory.Teens, 12, 250,
            "Постановка дихання та техніка кроля.", 17, DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Saturday);
        AddSection(basketball, t5, "Баскетбол: юнаки", SkillLevel.Intermediate, AgeCategory.Teens, 15, 190,
            "Командна гра, кидки й тактика.", 17, DayOfWeek.Tuesday, DayOfWeek.Friday);

        var today = clock.Now().Date;
        db.Promotions.AddRange(
            new Promotion
            {
                Title = "Тиждень йоги", Description = "Знижка на оренду залу та секції йоги.", DiscountPercent = 20,
                Sport = SportType.Yoga, ValidFrom = today, ValidTo = today.AddDays(30)
            },
            new Promotion
            {
                Title = "Новий сезон", Description = "Знижка на всі послуги мережі.", DiscountPercent = 5,
                ValidFrom = today, ValidTo = today.AddDays(60)
            });
        await db.SaveChangesAsync();
    }
}
