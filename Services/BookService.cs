using System.Text.RegularExpressions;
using Library.Api.Data;
using Library.Api.DTOs;
using Library.Api.DTOs.Books;
using Library.Api.Errors;
using Library.Api.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Library.Api.Services;

public partial class BookService(
    LibraryDbContext db,
    OpenLibraryClient openLibrary,
    ReservationQueue queue,
    TimeProvider timeProvider)
{
    [GeneratedRegex(@"^(\d{9}[\dX]|\d{13})$")]
    private static partial Regex IsbnRegex();

    [GeneratedRegex(@"\b(\d{4})\b")]
    private static partial Regex YearRegex();

    public async Task<PagedResponse<BookResponse>> ListAsync(
        BookListQuery query,
        CancellationToken cancellationToken)
    {
        await queue.MaterializeAsync(null, cancellationToken);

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
        var isbn = NormalizeIsbn(request.Isbn);
        var book = isbn is not null
            ? await BuildFromIsbnAsync(request, isbn, cancellationToken)
            : await BuildFromRequestAsync(request, cancellationToken);

        db.Books.Add(book);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
        })
        {
            throw new AppException(409, "Book with this ISBN already exists");
        }

        return BookResponse.From(book);
    }

    private async Task<Book> BuildFromRequestAsync(
        CreateBookRequest request,
        CancellationToken cancellationToken)
    {
        var title = request.Title?.Trim();
        if (string.IsNullOrEmpty(title))
        {
            throw new AppException(400, "Title is required");
        }

        var authors = await LoadByIdsAsync(db.Authors, a => a.Id, request.AuthorIds, "author", cancellationToken);
        var categories = await LoadByIdsAsync(db.Categories, c => c.Id, request.CategoryIds, "category", cancellationToken);

        return new Book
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
    }

    private async Task<Book> BuildFromIsbnAsync(
        CreateBookRequest request,
        string isbn,
        CancellationToken cancellationToken)
    {
        if (!IsbnRegex().IsMatch(isbn))
        {
            throw new AppException(400, "Invalid ISBN");
        }

        if (await db.Books.AnyAsync(b => b.Isbn == isbn, cancellationToken))
        {
            throw new AppException(409, "Book with this ISBN already exists");
        }

        var categories = await LoadByIdsAsync(db.Categories, c => c.Id, request.CategoryIds, "category", cancellationToken);

        var openLibraryBook = await openLibrary.GetByIsbnAsync(isbn, cancellationToken)
            ?? throw new AppException(404, $"Book with ISBN {isbn} was not found in Open Library");

        var authors = await FindOrCreateAuthorsAsync(openLibraryBook.AuthorNames, cancellationToken);

        return new Book
        {
            Title = openLibraryBook.Title.Length > 500
                ? openLibraryBook.Title[..500]
                : openLibraryBook.Title,
            Isbn = isbn,
            Description = openLibraryBook.NumberOfPages is { } pages
                ? $"Number of pages: {pages}"
                : null,
            PublicationYear = ExtractYear(openLibraryBook.PublishDate),
            TotalCopies = request.TotalCopies!.Value,
            AvailableCopies = request.TotalCopies.Value,
            CreatedAt = timeProvider.GetUtcNow(),
            Authors = authors,
            Categories = categories,
        };
    }

    private async Task<List<Author>> FindOrCreateAuthorsAsync(
        IReadOnlyList<string> names,
        CancellationToken cancellationToken)
    {
        if (names.Count == 0)
        {
            return [];
        }

        var existing = await db.Authors
            .Where(a => names.Contains(a.Name))
            .ToListAsync(cancellationToken);

        var created = names
            .Except(existing.Select(a => a.Name))
            .Select(name => new Author { Name = name })
            .ToList();
        db.Authors.AddRange(created);

        return [.. existing, .. created];
    }

    private static string? NormalizeIsbn(string? isbn) =>
        string.IsNullOrWhiteSpace(isbn)
            ? null
            : isbn.Replace("-", "").Replace(" ", "").ToUpperInvariant();

    private static int? ExtractYear(string? publishDate)
    {
        if (publishDate is null)
        {
            return null;
        }

        var match = YearRegex().Match(publishDate);
        return match.Success && int.TryParse(match.Groups[1].Value, out var year)
            && year is >= 1 and <= 9999
            ? year
            : null;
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

        await queue.MaterializeAsync(id, cancellationToken);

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

        if (book.AvailableCopies > 0)
        {
            book.AvailableCopies -= await queue.PromoteWaitingAsync(
                book, book.AvailableCopies, cancellationToken);
        }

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
