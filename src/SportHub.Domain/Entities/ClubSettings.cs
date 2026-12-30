namespace SportHub.Domain.Entities;

/// <summary>Налаштування мережі, які змінює адміністратор (один рядок у БД).</summary>
public class ClubSettings
{
    public int Id { get; set; } = 1;
    public int StandardBonusPercent { get; set; } = 5;
    public int PremiumBonusPercent { get; set; } = 10;
    public int PremiumDiscountPercent { get; set; } = 10;
    public int CorporateDiscountPercent { get; set; } = 15;
    public int MaxPointsPercent { get; set; } = 50;
    public decimal PremiumCardPrice { get; set; } = 800;
    public int ReminderHours { get; set; } = 24;
    public int PaymentTimeoutMinutes { get; set; } = 30;
}
