using Library.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Api.Data.Configurations;

public class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Book)
            .WithMany()
            .HasForeignKey(r => r.BookId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Copy)
            .WithMany()
            .HasForeignKey(r => r.CopyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(r => new { r.UserId, r.BookId })
            .IsUnique()
            .HasFilter("\"Status\" IN ('Waiting', 'Ready')")
            .HasDatabaseName("IX_Reservations_ActivePerUserBook");

        builder.HasIndex(r => new { r.BookId, r.Status, r.CreatedAt });
        builder.HasIndex(r => new { r.Status, r.ExpiresAt });
    }
}
