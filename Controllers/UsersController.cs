using Library.Api.Auth;
using Library.Api.DTOs.Loans;
using Library.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[ApiController]
[Route("api/users")]
public class UsersController(LoanService loanService) : ControllerBase
{
    [HttpGet("{id:int}/loans")]
    [Authorize]
    public async Task<ActionResult<IReadOnlyList<UserLoanResponse>>> GetLoans(
        int id,
        [FromQuery] string? filter,
        CancellationToken cancellationToken) =>
        Ok(await loanService.GetUserLoansAsync(
            id, filter, User.GetUserId(), User.IsInRole(Roles.Librarian), cancellationToken));
}
