using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Raqam.Domain.Accounts;
using Raqam.Domain.Imports;
using Raqam.Infrastructure.Identity;

namespace Raqam.Infrastructure.Persistence.Configurations;

public class ImportBatchConfiguration : IEntityTypeConfiguration<ImportBatch>
{
    public void Configure(EntityTypeBuilder<ImportBatch> builder)
    {
        builder.ToTable("ImportBatches", table =>
        {
            table.HasCheckConstraint(
                "CK_ImportBatches_Status_Valid",
                "\"Status\" IN ('Uploaded', 'Previewed', 'Confirmed', 'Cancelled')");

            table.HasCheckConstraint(
                "CK_ImportBatches_Counts_NotNegative",
                "\"TotalRows\" >= 0 AND \"ImportedRows\" >= 0 AND \"DuplicateRows\" >= 0 AND \"InvalidRows\" >= 0");
        });

        builder.HasKey(b => b.Id);

        builder.Property(b => b.OriginalFileName).HasMaxLength(ImportBatch.FileNameMaxLength).IsRequired();
        builder.Property(b => b.FileHash).HasMaxLength(ImportBatch.FileHashLength).IsRequired();
        builder.Property(b => b.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

        // The applied mapping as JSON text (D058); the domain reads it with ImportBatch.GetMapping().
        builder.Property(b => b.MappingJson).HasColumnType("jsonb");

        // PostgreSQL's xmin system column is the concurrency token (D027): it is what makes a second, simultaneous
        // confirm fail instead of creating the transactions twice (D060).
        builder.Property(b => b.Version).IsRowVersion();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // The batch's account must belong to the same owner, enforced by the database (see TransactionConfiguration).
        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(b => new { b.UserId, b.AccountId })
            .HasPrincipalKey(a => new { a.UserId, a.Id })
            .OnDelete(DeleteBehavior.Restrict);

        // (UserId, Id) is unique so rows and transactions can reference a batch together with its owner.
        builder.HasAlternateKey(b => new { b.UserId, b.Id });

        // History lists newest first; the hash lookup finds a file imported before.
        builder.HasIndex(b => new { b.UserId, b.CreatedAtUtc });
        builder.HasIndex(b => new { b.UserId, b.AccountId, b.FileHash });
    }
}
