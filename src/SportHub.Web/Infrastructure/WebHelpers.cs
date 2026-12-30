using System.Security.Claims;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SportHub.Application.Abstractions;
using SportHub.Application.Bookings;
using SportHub.Domain;

namespace SportHub.Web.Infrastructure;

public static class ClaimsPrincipalExtensions
{
    public static int GetId(this ClaimsPrincipal user) => int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
}

/// <summary>Перетворює винятки бізнес-логіки на відповіді у форматі ProblemDetails.</summary>
public class DomainExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        int? status = exception switch
        {
            NotFoundException => StatusCodes.Status404NotFound,
            DomainException => StatusCodes.Status400BadRequest,
            _ => null
        };
        if (status is null) return false;
        context.Response.StatusCode = status.Value;
        await context.Response.WriteAsJsonAsync(new ProblemDetails { Status = status, Title = exception.Message }, ct);
        return true;
    }
}

/// <summary>Щохвилини запускає обслуговування бронювань.</summary>
public class BookingBackgroundWorker(IServiceScopeFactory scopes, ILogger<BookingBackgroundWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<BookingMaintenanceService>().RunAsync(ct);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogError(e, "Помилка обслуговування бронювань");
            }
        } while (await timer.WaitForNextTickAsync(ct));
    }
}
