using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportHub.Application.Catalog;
using SportHub.Application.Notifications;
using SportHub.Application.Users;
using SportHub.Domain;
using SportHub.Domain.Entities;
using SportHub.Web.Infrastructure;

namespace SportHub.Web.Controllers;

[ApiController, Authorize, Route("api/profile")]
public class ProfileController(UserService users, CatalogService catalog, IWebHostEnvironment environment) : ControllerBase
{
    private const int MaxPhotoBytes = 2 * 1024 * 1024;

    [HttpGet]
    public Task<UserDto> Get(CancellationToken ct) => users.GetAsync(User.GetId(), ct);

    [HttpPut]
    public Task<UserDto> Update(ProfileInput input, CancellationToken ct) => users.UpdateProfileAsync(User.GetId(), input, ct);

    [HttpPost("photo")]
    public async Task<UserDto> UploadPhoto(IFormFile file, CancellationToken ct)
    {
        if (file.Length is 0 or > MaxPhotoBytes) throw new DomainException("Розмір фото – до 2 МБ.");
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        var bytes = buffer.ToArray();
        // Тип визначається за вмістом файлу, а не за його назвою.
        var extension = bytes.AsSpan().StartsWith<byte>([0xFF, 0xD8, 0xFF]) ? ".jpg"
            : bytes.AsSpan().StartsWith<byte>([0x89, 0x50, 0x4E, 0x47]) ? ".png"
            : throw new DomainException("Підтримуються лише фото JPG і PNG.");

        var folder = Path.Combine(environment.WebRootPath, "uploads");
        Directory.CreateDirectory(folder);
        var name = $"{Guid.NewGuid():N}{extension}";
        await System.IO.File.WriteAllBytesAsync(Path.Combine(folder, name), bytes, ct);
        return await users.SetPhotoAsync(User.GetId(), $"/uploads/{name}", ct);
    }

    [HttpPost("premium-card")]
    public Task<UserDto> BuyPremiumCard(CancellationToken ct) => users.BuyPremiumCardAsync(User.GetId(), ct);

    [HttpGet("offers")]
    public Task<OffersDto> GetOffers(CancellationToken ct) => catalog.GetOffersAsync(User.GetId(), ct);
}

[ApiController, Authorize, Route("api/subscriptions")]
public class SubscriptionsController(SubscriptionService subscriptions) : ControllerBase
{
    [HttpGet]
    public Task<List<SubscriptionDto>> Get(CancellationToken ct) => subscriptions.GetAsync(User.GetId(), ct);

    [AllowAnonymous, HttpGet("plans")]
    public List<PlanDto> GetPlans() => subscriptions.GetPlans();

    [HttpPost]
    public async Task<ActionResult<SubscriptionDto>> Buy(SubscriptionInput input, CancellationToken ct) =>
        CreatedAtAction(nameof(Get), await subscriptions.BuyAsync(User.GetId(), input.Type, ct));
}

[ApiController, Authorize, Route("api/notifications")]
public class NotificationsController(NotificationService notifications) : ControllerBase
{
    [HttpGet]
    public Task<List<Notification>> Get(CancellationToken ct) => notifications.GetAsync(User.GetId(), ct);

    [HttpPut("read")]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        await notifications.MarkAllReadAsync(User.GetId(), ct);
        return NoContent();
    }
}
