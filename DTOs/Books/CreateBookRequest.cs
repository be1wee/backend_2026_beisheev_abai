using System.ComponentModel.DataAnnotations;

namespace Library.Api.DTOs.Books;

public record CreateBookRequest(
    string? Isbn,
    [param: MaxLength(500)] string? Title,
    string? Description,
    [param: Range(1, 9999)] int? PublicationYear,
    [param: Required, Range(0, int.MaxValue)] int? TotalCopies,
    IReadOnlyList<int>? AuthorIds,
    IReadOnlyList<int>? CategoryIds);
