using Library.Api.Data;
using Library.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Library.Api.Services;

public class ReservationQueue(LibraryDbContext db, TimeProvider timeProvider)
{
    public static readonly TimeSpan HoldDuration = TimeSpan.FromHours(48);

    public async Task MaterializeAsync(int? bookId, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var expired = await db.Reservations
            .Include(r => r.Book)
            .Where(r => r.Status == ReservationStatus.Ready && r.ExpiresAt < now)
            .Where(r => bookId == null || r.BookId == bookId)
            .OrderBy(r => r.ExpiresAt)
            .ToListAsync(cancellationToken);

        foreach (var reservation in expired)
        {
            reservation.Status = ReservationStatus.Expired;
            await ReleaseCopyAsync(reservation.Book, cancellationToken);
        }

        if (expired.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task ReleaseCopyAsync(Book book, CancellationToken cancellationToken)
    {
        var promoted = await PromoteWaitingAsync(book, 1, cancellationToken);
        if (promoted == 0)
        {
            book.AvailableCopies += 1;
        }
    }

    public async Task<int> PromoteWaitingAsync(
        Book book,
        int maxCount,
        CancellationToken cancellationToken)
    {
        var waiting = await db.Reservations
            .Where(r => r.BookId == book.Id && r.Status == ReservationStatus.Waiting)
            .OrderBy(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .ToListAsync(cancellationToken);

        var promoted = 0;
        foreach (var reservation in waiting)
        {
            if (promoted >= maxCount)
            {
                break;
            }

            // EF возвращает уже отслеживаемые экземпляры: статус мог быть изменён
            // в этом же проходе, но в базе он ещё 'Waiting'
            if (reservation.Status != ReservationStatus.Waiting)
            {
                continue;
            }

            reservation.Status = ReservationStatus.Ready;
            reservation.ExpiresAt = timeProvider.GetUtcNow() + HoldDuration;
            promoted++;
        }

        return promoted;
    }
}
