using Library.Api.Auth;
using Library.Api.DTOs.Loans;
using Library.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[ApiController]
[Route("api/loans")]
public class LoansController(LoanService loanService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = Roles.Reader)]
    public async Task<ActionResult<LoanResponse>> Borrow(
        CreateLoanRequest request,
        CancellationToken cancellationToken) =>
        Ok(await loanService.BorrowAsync(User.GetUserId(), request.BookId!.Value, cancellationToken));

    [HttpPost("{id:int}/return")]
    [Authorize]
    public async Task<ActionResult<ReturnLoanResponse>> Return(
        int id,
        CancellationToken cancellationToken) =>
        Ok(await loanService.ReturnAsync(
            id, User.GetUserId(), User.IsInRole(Roles.Librarian), cancellationToken));
}
