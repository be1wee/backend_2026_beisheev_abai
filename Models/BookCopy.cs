namespace Library.Api.Models;

public class BookCopy
{
    public int Id { get; set; }
    public int BookId { get; set; }
    public Book Book { get; set; } = null!;
    public required string InventoryNumber { get; set; }
    public BookCopyStatus Status { get; set; }
    public BookCopyCondition Condition { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
