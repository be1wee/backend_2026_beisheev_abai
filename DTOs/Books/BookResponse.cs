using Library.Api.Models;

namespace Library.Api.DTOs.Books;

public record NamedRef(int Id, string Name);

public record BookResponse(
    int Id,
    string Title,
    string? Isbn,
    string? Description,
    int? PublicationYear,
    int TotalCopies,
    int AvailableCopies,
    IReadOnlyList<NamedRef> Authors,
    IReadOnlyList<NamedRef> Categories)
{
    public static BookResponse From(Book book) => new(
        book.Id,
        book.Title,
        book.Isbn,
        book.Description,
        book.PublicationYear,
        book.TotalCopies,
        book.AvailableCopies,
        book.Authors.OrderBy(a => a.Id).Select(a => new NamedRef(a.Id, a.Name)).ToList(),
        book.Categories.OrderBy(c => c.Id).Select(c => new NamedRef(c.Id, c.Name)).ToList());
}
