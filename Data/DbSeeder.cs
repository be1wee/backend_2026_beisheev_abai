using Library.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Library.Api.Data;

public class DbSeeder(
    LibraryDbContext db,
    IOptions<SeedOptions> options,
    IPasswordHasher<User> passwordHasher,
    TimeProvider timeProvider)
{
    private static readonly string[] DefaultCategories = ["Fiction", "Non-fiction", "Science", "History"];
    private static readonly string[] DefaultAuthors = ["J.R.R. Tolkien", "George Orwell", "Stephen Hawking"];

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var librarian = options.Value.Librarian;
        var emailExists = await db.Users.AnyAsync(u => u.Email == librarian.Email, cancellationToken);
        if (!emailExists)
        {
            var user = new User
            {
                Email = librarian.Email,
                Name = librarian.Name,
                PasswordHash = string.Empty,
                Role = UserRole.Librarian,
                IsActive = true,
                CreatedAt = timeProvider.GetUtcNow(),
            };
            user.PasswordHash = passwordHasher.HashPassword(user, librarian.Password);
            db.Users.Add(user);
        }

        var existingCategoryNames = await db.Categories
            .Where(c => DefaultCategories.Contains(c.Name))
            .Select(c => c.Name)
            .ToListAsync(cancellationToken);

        foreach (var name in DefaultCategories.Except(existingCategoryNames))
        {
            db.Categories.Add(new Category { Name = name });
        }

        var existingAuthorNames = await db.Authors
            .Where(a => DefaultAuthors.Contains(a.Name))
            .Select(a => a.Name)
            .ToListAsync(cancellationToken);

        foreach (var name in DefaultAuthors.Except(existingAuthorNames))
        {
            db.Authors.Add(new Author { Name = name });
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
