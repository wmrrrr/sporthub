using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SportHub.Application.Abstractions;
using SportHub.Application.Bookings;
using SportHub.Application.Catalog;
using SportHub.Application.Notifications;
using SportHub.Application.Statistics;
using SportHub.Application.Users;
using SportHub.Domain.Bookings.Validation;
using SportHub.Domain.Events;
using SportHub.Domain.Pricing;
using SportHub.Domain.Subscriptions;
using SportHub.Infrastructure.Payments;
using SportHub.Infrastructure.Persistence;
using SportHub.Infrastructure.Security;

namespace SportHub.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Єдине місце, де інтерфейси пов'язуються з реалізаціями.</summary>
    public static IServiceCollection AddSportHub(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(o => o.UseSqlite(connectionString));
        services.AddScoped<IAppDbContext>(p => p.GetRequiredService<AppDbContext>());
        services.AddScoped<DbSeeder>();

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ExternalAcquiringClient>();
        services.AddSingleton<IPaymentGateway, AcquiringPaymentAdapter>();

        services.AddSingleton<ICardPricingStrategy, StandardCardStrategy>();
        services.AddSingleton<ICardPricingStrategy, PremiumCardStrategy>();
        services.AddSingleton<ICardPricingStrategy, CorporateCardStrategy>();
        services.AddSingleton<PriceCalculator>();
        services.AddSingleton(_ => BookingValidationHandler.CreateDefault());

        services.AddSingleton<SubscriptionCreator, SingleSubscriptionCreator>();
        services.AddSingleton<SubscriptionCreator, MonthlySubscriptionCreator>();
        services.AddSingleton<SubscriptionCreator, CorporateSubscriptionCreator>();

        services.AddScoped<IClubEventObserver, NotificationObserver>();
        services.AddScoped<IClubEventObserver, LoyaltyObserver>();
        services.AddScoped<ClubEventPublisher>();

        services.AddScoped<BookingFacade>();
        services.AddScoped<BookingMaintenanceService>();
        services.AddScoped<CatalogService>();
        services.AddScoped<CatalogAdminService>();
        services.AddScoped<UserService>();
        services.AddScoped<SubscriptionService>();
        services.AddScoped<NotificationService>();
        services.AddScoped<StatisticsService>();
        return services;
    }
}
