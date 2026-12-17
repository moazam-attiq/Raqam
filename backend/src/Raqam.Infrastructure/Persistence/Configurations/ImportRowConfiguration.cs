using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Raqam.Domain.Categories;
using Raqam.Domain.Imports;
using Raqam.Infrastructure.Identity;

namespace Raqam.Infrastructure.Persistence.Configurations;

public class ImportRowConfiguration : IEntityTypeConfiguration<ImportRow>
{
    public void Configure(EntityTypeBuilder<ImportRow> builder)
    {
        builder.ToTable("ImportRows", table =>
        {
            table.HasCheckConstraint(
                "CK_ImportRows_Status_Valid",
                "\"Status\" IN ('Pending', 'Skipped', 'Valid', 'Invalid', 'PossibleDuplicate')");

            table.HasCheckConstraint(
                "CK_ImportRows_ParsedType_Valid",
                "\"ParsedType\" IS NULL OR \"ParsedType\" IN ('Income', 'Expense')");

            table.HasCheckConstraint(
                "CK_ImportRows_ParsedAmount_Positive",
                "\"ParsedAmount\" IS NULL OR \"ParsedAmount\" > 0");

            // Only a row that can be imported may be included (D059).
            table.HasCheckConstraint(
                "CK_ImportRows_Included_Importable",
                "\"Included\" = FALSE OR \"Status\" IN ('Valid', 'PossibleDuplicate')");

            table.HasCheckConstraint(
                "CK_ImportRows_RowNumber_Positive",
                "\"RowNumber\" >= 1");
        });

        builder.HasKey(r => r.Id);

        builder.Property(r => r.RawCells).HasColumnType("text[]").IsRequired();
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(r => r.Message).HasMaxLength(ImportRow.MessageMaxLength);
        builder.Property(r => r.ParsedDate).HasColumnType("date");
        builder.Property(r => r.ParsedAmount).HasPrecision(18, 2);
        builder.Property(r => r.ParsedType).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.ParsedDescription).HasMaxLength(Raqam.Domain.Transactions.Transaction.DescriptionMaxLength);
        builder.Property(r => r.ParsedReference).HasMaxLength(Raqam.Domain.Imports.ImportRowEvaluator.ReferenceMaxLength);
        builder.Property(r => r.DuplicateFingerprint).HasMaxLength(64);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // A row belongs to a batch of the same owner. Restrict: rows are removed explicitly when a batch is cancelled.
        builder.HasOne<ImportBatch>()
            .WithMany()
            .HasForeignKey(r => new { r.UserId, r.ImportBatchId })
            .HasPrincipalKey(b => new { b.UserId, b.Id })
            .OnDelete(DeleteBehavior.Restrict);

        // The chosen category must be the owner's; a NULL category skips the check.
        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(r => new { r.UserId, r.CategoryId })
            .HasPrincipalKey(c => new { c.UserId, c.Id })
            .OnDelete(DeleteBehavior.Restrict);

        // CreatedTransactionId has no foreign key on purpose: a transaction can be deleted (D029), and that must not be
        // blocked by, or leave anything dangling in, the staging rows.

        // One row per line of a batch; this also serves the batch's row lists, which are always owner-scoped (D026).
        builder.HasIndex(r => new { r.UserId, r.ImportBatchId, r.RowNumber }).IsUnique();
    }
}
