using Library.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Api.Data.Configurations;

public class FineConfiguration : IEntityTypeConfiguration<Fine>
{
    public void Configure(EntityTypeBuilder<Fine> builder)
    {
        builder.HasOne(f => f.Loan)
            .WithMany()
            .HasForeignKey(f => f.LoanId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(f => f.LoanId).IsUnique();

        builder.HasOne(f => f.User)
            .WithMany()
            .HasForeignKey(f => f.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(f => f.Amount).HasColumnType("decimal(10,2)");
        builder.Property(f => f.Reason).HasConversion<string>().HasMaxLength(20);
        builder.Property(f => f.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(f => new { f.UserId, f.Status });
    }
}
