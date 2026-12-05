using Library.Api.Data;
using Library.Api.DTOs.Loans;
using Library.Api.Errors;
using Library.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Library.Api.Services;

public class LoanService(LibraryDbContext db, ReservationQueue queue, TimeProvider timeProvider)
{
    public const int MaxActiveLoans = 5;
    public static readonly TimeSpan LoanDuration = TimeSpan.FromDays(14);

    public async Task<LoanResponse> BorrowAsync(
        int userId,
        int bookId,
        CancellationToken cancellationToken)
    {
        await queue.MaterializeAsync(bookId, cancellationToken);

        var book = await db.Books.SingleOrDefaultAsync(b => b.Id == bookId, cancellationToken)
            ?? throw new AppException(404, $"Book {bookId} was not found");

        await EnsureNoOverdueAsync(userId, cancellationToken);

        var activeLoans = await db.Loans.CountAsync(
            l => l.UserId == userId && l.Status == LoanStatus.Active, cancellationToken);
        if (activeLoans >= MaxActiveLoans)
        {
            throw new AppException(409, $"Active loan limit ({MaxActiveLoans}) reached");
        }

        var readyReservation = await db.Reservations.SingleOrDefaultAsync(
            r => r.UserId == userId && r.BookId == bookId && r.Status == ReservationStatus.Ready,
            cancellationToken);

        if (readyReservation is not null)
        {
            readyReservation.Status = ReservationStatus.Fulfilled;
        }
        else
        {
            if (book.AvailableCopies == 0)
            {
                throw new AppException(409, "Book is not available");
            }

            book.AvailableCopies -= 1;

            var waitingReservation = await db.Reservations.SingleOrDefaultAsync(
                r => r.UserId == userId && r.BookId == bookId && r.Status == ReservationStatus.Waiting,
                cancellationToken);
            if (waitingReservation is not null)
            {
                waitingReservation.Status = ReservationStatus.Fulfilled;
            }
        }

        var now = timeProvider.GetUtcNow();
        var loan = new Loan
        {
            UserId = userId,
            BookId = bookId,
            BorrowedAt = now,
            DueAt = now + LoanDuration,
            Status = LoanStatus.Active,
        };
        db.Loans.Add(loan);
        await db.SaveChangesAsync(cancellationToken);

        return new LoanResponse(loan.Id, loan.BookId, loan.UserId, loan.BorrowedAt, loan.DueAt, loan.Status);
    }

    public async Task<ReturnLoanResponse> ReturnAsync(
        int loanId,
        int currentUserId,
        bool isLibrarian,
        CancellationToken cancellationToken)
    {
        var loan = await db.Loans
            .Include(l => l.Book)
            .SingleOrDefaultAsync(l => l.Id == loanId, cancellationToken)
            ?? throw new AppException(404, $"Loan {loanId} was not found");

        if (loan.UserId != currentUserId && !isLibrarian)
        {
            throw new AppException(403, "Only the borrower or a librarian can return a loan");
        }

        if (loan.Status == LoanStatus.Returned)
        {
            throw new AppException(409, "Loan is already returned");
        }

        await queue.MaterializeAsync(loan.BookId, cancellationToken);

        loan.Status = LoanStatus.Returned;
        loan.ReturnedAt = timeProvider.GetUtcNow();
        await queue.ReleaseCopyAsync(loan.Book, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return new ReturnLoanResponse(loan.Id, loan.BookId, loan.UserId, loan.Status, loan.ReturnedAt);
    }

    public async Task<IReadOnlyList<UserLoanResponse>> GetUserLoansAsync(
        int userId,
        string? filter,
        int currentUserId,
        bool isLibrarian,
        CancellationToken cancellationToken)
    {
        if (userId != currentUserId && !isLibrarian)
        {
            throw new AppException(403, "Only the user themself or a librarian can view loans");
        }

        if (!await db.Users.AnyAsync(u => u.Id == userId, cancellationToken))
        {
            throw new AppException(404, $"User {userId} was not found");
        }

        var now = timeProvider.GetUtcNow();
        var loans = db.Loans.AsNoTracking().Where(l => l.UserId == userId);

        loans = filter switch
        {
            null or "" => loans,
            "active" => loans.Where(l => l.Status == LoanStatus.Active),
            "overdue" => loans.Where(l => l.Status == LoanStatus.Active && l.DueAt < now),
            "history" => loans.Where(l => l.Status == LoanStatus.Returned),
            _ => throw new AppException(400, "filter must be one of: active, overdue, history"),
        };

        return await loans
            .OrderByDescending(l => l.BorrowedAt)
            .ThenByDescending(l => l.Id)
            .Select(l => new UserLoanResponse(
                l.Id,
                new BookRef(l.Book.Id, l.Book.Title),
                l.BorrowedAt,
                l.DueAt,
                l.ReturnedAt,
                l.Status,
                l.Status == LoanStatus.Active && l.DueAt < now))
            .ToListAsync(cancellationToken);
    }

    private async Task EnsureNoOverdueAsync(int userId, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var hasOverdue = await db.Loans.AnyAsync(
            l => l.UserId == userId && l.Status == LoanStatus.Active && l.DueAt < now,
            cancellationToken);
        if (hasOverdue)
        {
            throw new AppException(409, "Overdue loans must be returned first");
        }
    }
}
