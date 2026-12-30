namespace SportHub.Domain.Entities;

public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Phone { get; set; } = "";
    public string? PhotoUrl { get; set; }
    public UserRole Role { get; set; } = UserRole.Client;
    public CardType Card { get; set; } = CardType.Standard;
    public int BonusPoints { get; private set; }

    /// <summary>Улюблені види спорту: за ними добираються персональні пропозиції.</summary>
    public List<SportType> Preferences { get; set; } = [];

    public void AddPoints(int points)
    {
        if (points < 0) throw new DomainException("Кількість балів не може бути від'ємною.");
        BonusPoints += points;
    }

    public void SpendPoints(int points)
    {
        if (points < 0 || points > BonusPoints) throw new DomainException("Недостатньо бонусних балів.");
        BonusPoints -= points;
    }

    /// <summary>Повертає нараховані бали після скасування; баланс не стає від'ємним.</summary>
    public void RevokePoints(int points) => BonusPoints = Math.Max(0, BonusPoints - points);
}
