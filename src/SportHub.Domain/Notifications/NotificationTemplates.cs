using SportHub.Domain.Entities;

namespace SportHub.Domain.Notifications;

/// <summary>
/// Патерн Template Method. <see cref="Create"/> задає незмінну структуру
/// (привітання, зміст, підпис), а підкласи визначають тип, заголовок і зміст.
/// </summary>
public abstract class NotificationTemplate
{
    protected abstract NotificationType Type { get; }
    protected abstract string Title { get; }
    protected abstract string GetContent();
    protected virtual string GetFooter() => "Ваш SportHub";

    public Notification Create(User user, DateTime now) => new()
    {
        UserId = user.Id,
        Type = Type,
        Title = Title,
        Body = $"Вітаємо, {user.FullName}! {GetContent()} {GetFooter()}",
        CreatedAt = now
    };
}

public class BookingConfirmedTemplate(Booking booking) : NotificationTemplate
{
    protected override NotificationType Type => NotificationType.Booking;
    protected override string Title => "Бронювання підтверджено";
    protected override string GetContent() =>
        $"«{booking.Title}», {booking.Start:dd.MM.yyyy HH:mm}. Сплачено {booking.TotalPrice:0.00} грн.";
}

public class BookingCancelledTemplate(Booking booking) : NotificationTemplate
{
    protected override NotificationType Type => NotificationType.Booking;
    protected override string Title => "Бронювання скасовано";
    protected override string GetContent() => $"«{booking.Title}», {booking.Start:dd.MM.yyyy HH:mm}, скасовано.";
}

public class ReminderTemplate(Booking booking) : NotificationTemplate
{
    protected override NotificationType Type => NotificationType.Reminder;
    protected override string Title => "Нагадування про тренування";
    protected override string GetContent() =>
        $"Чекаємо на вас {booking.Start:dd.MM.yyyy} о {booking.Start:HH:mm}: «{booking.Title}».";
    protected override string GetFooter() => "Не забудьте спортивну форму! Ваш SportHub";
}

public class BonusTemplate(int points, int balance) : NotificationTemplate
{
    protected override NotificationType Type => NotificationType.Bonus;
    protected override string Title => "Нараховано бонуси";
    protected override string GetContent() => $"Нараховано балів: {points}. Поточний баланс: {balance}.";
}

public class NewSectionTemplate(Section section) : NotificationTemplate
{
    protected override NotificationType Type => NotificationType.News;
    protected override string Title => "Нова секція";
    protected override string GetContent() => $"Відкрито запис до секції «{section.Name}». {section.Description}";
}

public class PromotionTemplate(Promotion promotion) : NotificationTemplate
{
    protected override NotificationType Type => NotificationType.Promotion;
    protected override string Title => "Нова акція";
    protected override string GetContent() =>
        $"«{promotion.Title}»: знижка {promotion.DiscountPercent}% до {promotion.ValidTo:dd.MM.yyyy}.";
}
