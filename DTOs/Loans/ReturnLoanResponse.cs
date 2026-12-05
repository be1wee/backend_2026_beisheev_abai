using Library.Api.Models;

namespace Library.Api.DTOs.Loans;

public record ReturnLoanResponse(
    int Id,
    int BookId,
    int UserId,
    LoanStatus Status,
    DateTimeOffset? ReturnedAt);
