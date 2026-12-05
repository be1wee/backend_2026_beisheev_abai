using Library.Api.Data;
using Library.Api.DTOs;
using Library.Api.DTOs.Books;
using Library.Api.Errors;
using Library.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Library.Api.Services;

public class BookService(LibraryDbContext db, TimeProvider timeProvider)
{
    public async Task<PagedResponse<BookResponse>> ListAsync(
        BookListQuery query,
        CancellationToken cancellationToken)
    {
        var books = db.Books.AsNoTracking();

        var search = query.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            var pattern = $"%{Ekranirovat(search)}%";
            books = books.Where(b =>
                EF.Functions.ILike(b.Title, pattern) ||
                (b.Description != null && EF.Functions.ILike(b.Description, pattern)));
        }

        var isbn = query.Isbn?.Trim();
        if (!string.IsNullOrEmpty(isbn))
        {
            books = books.Where(b => b.Isbn == isbn);
        }

        if (query.CategoryId is { } categoryId)
        {
            books = books.Where(b => b.Categories.Any(c => c.Id == categoryId));
        }

        if (query.AuthorId is { } authorId)
        {
            books = books.Where(b => b.Authors.Any(a => a.Id == authorId));
        }

        if (query.Available is { } available)
        {
            books = available
                ? books.Where(b => b.AvailableCopies > 0)
                : books.Where(b => b.AvailableCopies == 0);
        }

        var total = await books.CountAsync(cancellationToken);
        var items = await books
            .OrderBy(b => b.Id)
            .Skip((query.Page - 1) * query.Limit)
            .Take(query.Limit)
            .Select(b => new BookResponse(
                b.Id,
                b.Title,
                b.Isbn,
                b.Description,
                b.PublicationYear,
                b.TotalCopies,
                b.AvailableCopies,
                b.Authors.OrderBy(a => a.Id).Select(a => new NamedRef(a.Id, a.Name)).ToList(),
                b.Categories.OrderBy(c => c.Id).Select(c => new NamedRef(c.Id, c.Name)).ToList()))
            .ToListAsync(cancellationToken);

        return new PagedResponse<BookResponse>(items, total, query.Page, query.Limit);
    }

    public async Task<BookResponse> CreateAsync(
        CreateBookRequest request,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.Isbn))
        {
            throw new AppException(400, "in development...");
        }

        var title = request.Title?.Trim();
        if (string.IsNullOrEmpty(title))
        {
            throw new AppException(400, "Title is required");
        }

        var authors = await LoadByIdsAsync(db.Authors, a => a.Id, request.AuthorIds, "author", cancellationToken); 
        var categories = await LoadByIdsAsync(db.Categories, c => c.Id, request.CategoryIds, "category", cancellationToken);

        var book = new Book
        {
            Title = title,
            Description = request.Description,
            PublicationYear = request.PublicationYear,
            TotalCopies = request.TotalCopies!.Value,
            AvailableCopies = request.TotalCopies.Value,
            CreatedAt = timeProvider.GetUtcNow(),
            Authors = authors,
            Categories = categories,
        };
        db.Books.Add(book);
        await db.SaveChangesAsync(cancellationToken);

        return BookResponse.From(book);
    }

    public async Task<BookResponse> UpdateAsync(
        int id,
        UpdateBookRequest request,
        CancellationToken cancellationToken)
    {
        var book = await db.Books
            .Include(b => b.Authors)
            .Include(b => b.Categories)
            .SingleOrDefaultAsync(b => b.Id == id, cancellationToken)
            ?? throw new AppException(404, $"Book {id} was not found");

        var activeLoans = await db.Loans.CountAsync(
            l => l.BookId == id && l.Status == LoanStatus.Active, cancellationToken);
        var readyReservations = await db.Reservations.CountAsync(
            r => r.BookId == id && r.Status == ReservationStatus.Ready, cancellationToken);
        var minimum = activeLoans + readyReservations;

        var totalCopies = request.TotalCopies!.Value;
        if (totalCopies < minimum)
        {
            throw new AppException(
                409,
                $"total_copies cannot be less than active loans + ready reservations ({minimum})");
        }

        book.Title = request.Title.Trim();
        book.Description = request.Description;
        book.PublicationYear = request.PublicationYear;
        book.TotalCopies = totalCopies;
        book.AvailableCopies = totalCopies - minimum;

        var authors = await LoadByIdsAsync(db.Authors, a => a.Id, request.AuthorIds, "author", cancellationToken);
        var categories = await LoadByIdsAsync(db.Categories, c => c.Id, request.CategoryIds, "category", cancellationToken);
        book.Authors.Clear();
        book.Authors.AddRange(authors);
        book.Categories.Clear();
        book.Categories.AddRange(categories);

        await db.SaveChangesAsync(cancellationToken);

        return BookResponse.From(book);
    }

    private static async Task<List<TEntity>> LoadByIdsAsync<TEntity>(
        IQueryable<TEntity> source,
        Func<TEntity, int> idSelector,
        IReadOnlyList<int>? ids,
        string entityName,
        CancellationToken cancellationToken)
        where TEntity : class
    {
        var requested = ids?.Distinct().ToList() ?? [];
        if (requested.Count == 0)
        {
            return [];
        }

        var entities = await source
            .Where(e => requested.Contains(EF.Property<int>(e, "Id")))
            .ToListAsync(cancellationToken);

        var missing = requested.Except(entities.Select(idSelector)).ToList();
        if (missing.Count > 0)
        {
            throw new AppException(400, $"Unknown {entityName} ids: {string.Join(", ", missing)}");
        }

        return entities;
    }

    private static string Ekranirovat(string value) =>
        value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
