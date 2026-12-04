namespace Library.Api.Data;

public class SeedOptions
{
    public const string SectionName = "Seed";

    public LibrarianSeed Librarian { get; set; } = new();

    public class LibrarianSeed
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }
}
