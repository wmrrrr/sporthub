using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportHub.Application.Bookings;
using SportHub.Application.Statistics;
using SportHub.Application.Users;
using SportHub.Domain.Entities;

namespace SportHub.Web.Controllers;

[ApiController, Authorize(Roles = "Admin"), Route("api/admin")]
public class AdminController(StatisticsService statistics, UserService users, BookingFacade bookings) : ControllerBase
{
    [HttpGet("statistics")]
    public Task<StatisticsDto> GetStatistics(CancellationToken ct) => statistics.GetAsync(ct);

    [HttpGet("settings")]
    public Task<ClubSettings> GetSettings(CancellationToken ct) => statistics.GetSettingsAsync(ct);

    [HttpPut("settings")]
    public Task<ClubSettings> UpdateSettings(SettingsInput input, CancellationToken ct) => statistics.UpdateSettingsAsync(input, ct);

    [HttpGet("clients")]
    public Task<List<UserDto>> GetClients(CancellationToken ct) => users.GetClientsAsync(ct);

    [HttpPut("clients/{id:int}/card")]
    public Task<UserDto> SetCard(int id, CardInput input, CancellationToken ct) => users.SetCardAsync(id, input.Card, ct);

    [HttpGet("bookings")]
    public Task<List<BookingDto>> GetBookings(CancellationToken ct) => bookings.GetHistoryAsync(null, ct);

    [HttpPost("bookings/{id:int}/cancellation")]
    public Task<BookingDto> CancelBooking(int id, CancellationToken ct) => bookings.CancelAsync(null, id, ct);
}
