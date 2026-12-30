using System.ComponentModel.DataAnnotations;
using SportHub.Domain.Entities;
using SportHub.Domain.Pricing;

namespace SportHub.Application.Bookings;

/// <summary>Запит на бронювання: заповнюється або HallId, або SectionId.</summary>
public record BookingInput(
    int? HallId,
    int? SectionId,
    DateTime Start,
    [Range(1, 4)] int Hours = 1,
    ExtraServices Extras = ExtraServices.None,
    bool UseSubscription = false,
    bool UsePoints = false);

public record QuoteDto(decimal Total, IReadOnlyList<PriceLine> Lines, int PointsSpent);

public record BookingDto(
    int Id, string Title, string CenterName, string HallName, bool IsSection, SportType Sport,
    DateTime Start, DateTime End, BookingStatus Status, decimal TotalPrice, string PriceDetails,
    int PointsSpent, int PointsEarned, string ClientName, DateTime CreatedAt)
{
    public static BookingDto From(Booking b) => new(
        b.Id, b.Title, b.Hall!.Center!.Name, b.Hall.Name, b.SectionId is not null, b.Section?.Sport ?? b.Hall.Sport,
        b.Start, b.End, b.Status, b.TotalPrice, b.PriceDetails, b.PointsSpent, b.PointsEarned,
        b.User?.FullName ?? "", b.CreatedAt);
}
