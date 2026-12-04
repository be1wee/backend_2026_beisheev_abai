using Library.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Api.Data.Configurations;

public class BookConfiguration : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> builder)
    {
        builder.Property(b => b.Title).HasMaxLength(500).IsRequired();
        builder.Property(b => b.Isbn).HasMaxLength(20);
        builder.HasIndex(b => b.Isbn).IsUnique();
        builder.Property(b => b.Version).IsRowVersion();

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Book_TotalCopies_NonNegative", "\"TotalCopies\" >= 0");
            t.HasCheckConstraint("CK_Book_AvailableCopies_Range", "\"AvailableCopies\" >= 0 AND \"AvailableCopies\" <= \"TotalCopies\"");
        });

        builder.HasMany(b => b.Authors)
            .WithMany(a => a.Books)
            .UsingEntity(j => j.ToTable("BookAuthors"));

        builder.HasMany(b => b.Categories)
            .WithMany(c => c.Books)
            .UsingEntity(j => j.ToTable("BookCategories"));
    }
}
