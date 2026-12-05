using Library.Api.Data;
using Library.Api.DTOs.Reservations;
using Library.Api.Errors;
using Library.Api.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Library.Api.Services;

public class ReservationService(LibraryDbContext db, ReservationQueue queue, TimeProvider timeProvider)
{
    public async Task<ReservationResponse> CreateAsync(
        int userId,
        int bookId,
        CancellationToken cancellationToken)
    {
        await queue.MaterializeAsync(bookId, cancellationToken);

        var book = await db.Books.SingleOrDefaultAsync(b => b.Id == bookId, cancellationToken)
            ?? throw new AppException(404, $"Book {bookId} was not found");

        var now = timeProvider.GetUtcNow();
        var hasOverdue = await db.Loans.AnyAsync(
            l => l.UserId == userId && l.Status == LoanStatus.Active && l.DueAt < now,
            cancellationToken);
        if (hasOverdue)
        {
            throw new AppException(409, "Overdue loans must be returned first");
        }

        if (book.AvailableCopies > 0)
        {
            throw new AppException(409, "Book is available, borrow it instead");
        }

        var hasActive = await db.Reservations.AnyAsync(
            r => r.UserId == userId && r.BookId == bookId
                && (r.Status == ReservationStatus.Waiting || r.Status == ReservationStatus.Ready),
            cancellationToken);
        if (hasActive)
        {
            throw new AppException(409, "You already have an active reservation for this book");
        }

        var reservation = new Reservation
        {
            UserId = userId,
            BookId = bookId,
            CreatedAt = now,
            Status = ReservationStatus.Waiting,
        };
        db.Reservations.Add(reservation);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
        })
        {
            throw new AppException(409, "You already have an active reservation for this book");
        }

        return ReservationResponse.From(reservation);
    }

    public async Task<ReservationResponse> CancelAsync(
        int id,
        int currentUserId,
        bool isLibrarian,
        CancellationToken cancellationToken)
    {
        var reservation = await db.Reservations
            .Include(r => r.Book)
            .SingleOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new AppException(404, $"Reservation {id} was not found");

        if (reservation.UserId != currentUserId && !isLibrarian)
        {
            throw new AppException(403, "Only the reservation owner or a librarian can cancel it");
        }

        await queue.MaterializeAsync(reservation.BookId, cancellationToken);

        if (reservation.Status == ReservationStatus.Fulfilled)
        {
            throw new AppException(409, "Reservation is already fulfilled");
        }

        if (reservation.Status is not (ReservationStatus.Waiting or ReservationStatus.Ready))
        {
            throw new AppException(409, "Reservation is not active");
        }

        var wasReady = reservation.Status == ReservationStatus.Ready;
        reservation.Status = ReservationStatus.Cancelled;

        if (wasReady)
        {
            await queue.ReleaseCopyAsync(reservation.Book, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);

        return ReservationResponse.From(reservation);
    }
}
