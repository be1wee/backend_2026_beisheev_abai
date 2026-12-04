namespace Library.Api.Domain;

public class Category
{
    public int Id { get; set; }
    public required string Name { get; set; }

    public List<Book> Books { get; set; } = [];
}
