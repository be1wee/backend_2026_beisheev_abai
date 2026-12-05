using Library.Api.Models;

namespace Library.Api.DTOs.Reservations;

public record ReservationResponse(
    int Id,
    int BookId,
    int UserId,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ExpiresAt,
    ReservationStatus Status)
{
    public static ReservationResponse From(Reservation reservation) => new(
        reservation.Id,
        reservation.BookId,
        reservation.UserId,
        reservation.CreatedAt,
        reservation.ExpiresAt,
        reservation.Status);
}
