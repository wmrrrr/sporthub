using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportHub.Application.Bookings;
using SportHub.Web.Infrastructure;

namespace SportHub.Web.Controllers;

[ApiController, Authorize, Route("api/bookings")]
public class BookingsController(BookingFacade bookings) : ControllerBase
{
    [HttpGet]
    public Task<List<BookingDto>> Get(CancellationToken ct) => bookings.GetHistoryAsync(User.GetId(), ct);

    /// <summary>Попередній розрахунок вартості без створення бронювання.</summary>
    [HttpPost("quote")]
    public Task<QuoteDto> Quote(BookingInput input, CancellationToken ct) => bookings.QuoteAsync(User.GetId(), input, ct);

    [HttpPost]
    public async Task<ActionResult<BookingDto>> Create(BookingInput input, CancellationToken ct) =>
        CreatedAtAction(nameof(Get), await bookings.CreateAsync(User.GetId(), input, ct));

    [HttpPost("{id:int}/payment")]
    public Task<BookingDto> Pay(int id, CancellationToken ct) => bookings.PayAsync(User.GetId(), id, ct);

    [HttpPost("{id:int}/cancellation")]
    public Task<BookingDto> Cancel(int id, CancellationToken ct) => bookings.CancelAsync(User.GetId(), id, ct);
}
