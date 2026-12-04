namespace Library.Api.Domain;

public class Book
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public string? Isbn { get; set; }
    public string? Description { get; set; }
    public int? PublicationYear { get; set; }
    public int TotalCopies { get; set; }
    public int AvailableCopies { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public uint Version { get; set; }

    public List<Author> Authors { get; set; } = [];
    public List<Category> Categories { get; set; } = [];
}
