using System.ComponentModel.DataAnnotations;
using SportHub.Domain.Entities;

namespace SportHub.Application.Users;

public record RegisterInput(
    [Required, StringLength(100, MinimumLength = 3)] string FullName,
    [Required, EmailAddress, StringLength(100)] string Email,
    [Required, StringLength(100, MinimumLength = 8)] string Password,
    [Phone, StringLength(20)] string? Phone);

public record LoginInput([Required] string Email, [Required] string Password);

public record ProfileInput(
    [Required, StringLength(100, MinimumLength = 3)] string FullName,
    [Phone, StringLength(20)] string? Phone,
    [Required] List<SportType> Preferences);

public record CardInput(CardType Card);

public record UserDto(
    int Id, string FullName, string Email, string Phone, string? PhotoUrl, UserRole Role, CardType Card,
    int BonusPoints, IReadOnlyList<SportType> Preferences)
{
    public static UserDto From(User u) => new(
        u.Id, u.FullName, u.Email, u.Phone, u.PhotoUrl, u.Role, u.Card, u.BonusPoints, u.Preferences);
}

public record PlanDto(SubscriptionType Type, string Name, string Description, decimal Price);
public record SubscriptionInput(SubscriptionType Type);
public record SubscriptionDto(
    int Id, SubscriptionType Type, string Name, decimal Price, DateTime ValidFrom, DateTime ValidTo, int? VisitsLeft, bool IsActive);
