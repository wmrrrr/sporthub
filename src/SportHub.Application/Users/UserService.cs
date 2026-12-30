using Microsoft.EntityFrameworkCore;
using SportHub.Application.Abstractions;
using SportHub.Domain;
using SportHub.Domain.Entities;

namespace SportHub.Application.Users;

/// <summary>Реєстрація, вхід, профіль і картка клієнта.</summary>
public class UserService(IAppDbContext db, IPasswordHasher hasher, IPaymentGateway payments)
{
    public async Task<UserDto> RegisterAsync(RegisterInput input, CancellationToken ct)
    {
        var email = Normalize(input.Email);
        if (await db.Users.AnyAsync(u => u.Email == email, ct))
            throw new DomainException("Користувач із такою поштою вже існує.");
        var user = new User
        {
            FullName = input.FullName.Trim(), Email = email, Phone = input.Phone ?? "", PasswordHash = hasher.Hash(input.Password)
        };
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        return UserDto.From(user);
    }

    /// <returns>null, якщо пошта або пароль неправильні.</returns>
    public async Task<UserDto?> LoginAsync(LoginInput input, CancellationToken ct)
    {
        var email = Normalize(input.Email);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
        return user is not null && hasher.Verify(input.Password, user.PasswordHash) ? UserDto.From(user) : null;
    }

    public async Task<UserDto> GetAsync(int id, CancellationToken ct) => UserDto.From(await FindAsync(id, ct));

    public async Task<List<UserDto>> GetClientsAsync(CancellationToken ct) =>
        (await db.Users.Where(u => u.Role == UserRole.Client).OrderBy(u => u.FullName).ToListAsync(ct))
        .Select(UserDto.From).ToList();

    public Task<UserDto> UpdateProfileAsync(int id, ProfileInput input, CancellationToken ct) => ChangeAsync(id, user =>
    {
        user.FullName = input.FullName.Trim();
        user.Phone = input.Phone ?? "";
        user.Preferences = input.Preferences.Distinct().ToList();
    }, ct);

    public Task<UserDto> SetPhotoAsync(int id, string url, CancellationToken ct) => ChangeAsync(id, u => u.PhotoUrl = url, ct);

    public Task<UserDto> SetCardAsync(int id, CardType card, CancellationToken ct) => ChangeAsync(id, u => u.Card = card, ct);

    public Task<UserDto> BuyPremiumCardAsync(int id, CancellationToken ct) => db.InTransactionAsync(async () =>
    {
        var user = await FindAsync(id, ct);
        if (user.Card == CardType.Premium) throw new DomainException("У вас уже є преміум-картка.");
        var settings = await db.Settings.SingleAsync(ct);
        await payments.ChargeAsync(settings.PremiumCardPrice, "Преміум-картка", ct);
        user.Card = CardType.Premium;
        await db.SaveChangesAsync(ct);
        return UserDto.From(user);
    }, ct);

    private async Task<UserDto> ChangeAsync(int id, Action<User> change, CancellationToken ct)
    {
        var user = await FindAsync(id, ct);
        change(user);
        await db.SaveChangesAsync(ct);
        return UserDto.From(user);
    }

    private async Task<User> FindAsync(int id, CancellationToken ct) =>
        await db.Users.FindAsync([id], ct) ?? throw new NotFoundException("Користувача не знайдено.");

    private static string Normalize(string email) => email.Trim().ToLowerInvariant();
}
