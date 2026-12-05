using System.ComponentModel.DataAnnotations;

namespace Library.Api.DTOs.Reservations;

public record CreateReservationRequest([param: Required] int? BookId);
