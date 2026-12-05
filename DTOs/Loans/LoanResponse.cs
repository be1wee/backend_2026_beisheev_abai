using Library.Api.Models;

namespace Library.Api.DTOs.Loans;

public record LoanResponse(
    int Id,
    int BookId,
    int UserId,
    DateTimeOffset BorrowedAt,
    DateTimeOffset DueAt,
    LoanStatus Status);
