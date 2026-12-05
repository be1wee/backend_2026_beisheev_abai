using Library.Api.Auth;
using Library.Api.DTOs.Reservations;
using Library.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[ApiController]
[Route("api/reservations")]
public class ReservationsController(ReservationService reservationService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = Roles.Reader)]
    public async Task<ActionResult<ReservationResponse>> Create(
        CreateReservationRequest request,
        CancellationToken cancellationToken) =>
        Ok(await reservationService.CreateAsync(User.GetUserId(), request.BookId!.Value, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize]
    public async Task<ActionResult<ReservationResponse>> Cancel(
        int id,
        CancellationToken cancellationToken) =>
        Ok(await reservationService.CancelAsync(
            id, User.GetUserId(), User.IsInRole(Roles.Librarian), cancellationToken));
}
