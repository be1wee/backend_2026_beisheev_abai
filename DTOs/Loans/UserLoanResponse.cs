using Library.Api.Models;

namespace Library.Api.DTOs.Loans;

public record BookRef(int Id, string Title);

public record UserLoanResponse(
    int Id,
    BookRef Book,
    DateTimeOffset BorrowedAt,
    DateTimeOffset DueAt,
    DateTimeOffset? ReturnedAt,
    LoanStatus Status,
    bool IsOverdue);
