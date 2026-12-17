using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Raqam.Domain.Accounts;
using Raqam.Domain.Categories;
using Raqam.Domain.Debts;
using Raqam.Domain.Imports;
using Raqam.Domain.RecurringTransactions;
using Raqam.Domain.Transactions;
using Raqam.Infrastructure.Identity;

namespace Raqam.Infrastructure.Persistence.Configurations;

public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("Transactions", table =>
        {
            // Money is always positive; the type gives the direction (D005).
            table.HasCheckConstraint(
                "CK_Transactions_Amount_Positive",
                "\"Amount\" > 0");

            table.HasCheckConstraint(
                "CK_Transactions_Type_Valid",
                "\"Type\" IN ('Income', 'Expense', 'Transfer', 'DebtLent', 'DebtBorrowed', 'DebtRepaymentReceived', 'DebtRepaymentPaid')");

            // Ordinary shapes are unchanged. Protected debt entries have exactly one
            // account and no category, and their source IDs cannot overlap other sources.
            table.HasCheckConstraint("CK_Transactions_Shape",
                """
                ("Type" = 'Transfer' AND "DestinationAccountId" IS NOT NULL AND "CategoryId" IS NULL
                    AND "DestinationAccountId" <> "SourceAccountId")
                OR ("Type" IN ('Income', 'Expense') AND "DestinationAccountId" IS NULL AND "CategoryId" IS NOT NULL)
                OR ("Type" IN ('DebtLent', 'DebtBorrowed', 'DebtRepaymentReceived', 'DebtRepaymentPaid')
                    AND "DestinationAccountId" IS NULL AND "CategoryId" IS NULL)
                """);
            table.HasCheckConstraint("CK_Transactions_DebtSource",
                """
                ("Type" IN ('Income', 'Expense', 'Transfer') AND "DebtId" IS NULL AND "DebtRepaymentId" IS NULL)
                OR ("Type" IN ('DebtLent', 'DebtBorrowed') AND "DebtId" IS NOT NULL AND "DebtRepaymentId" IS NULL
                    AND "ImportBatchId" IS NULL AND "RecurringTransactionId" IS NULL AND "RecurringOccurrenceDate" IS NULL)
                OR ("Type" IN ('DebtRepaymentReceived', 'DebtRepaymentPaid') AND "DebtId" IS NOT NULL AND "DebtRepaymentId" IS NOT NULL
                    AND "ImportBatchId" IS NULL AND "RecurringTransactionId" IS NULL AND "RecurringOccurrenceDate" IS NULL)
                """);

            // A recurring entry has an immutable occurrence date and cannot also be imported.
            table.HasCheckConstraint("CK_Transactions_RecurringSource",
                "(\"RecurringTransactionId\" IS NULL AND \"RecurringOccurrenceDate\" IS NULL) " +
                "OR (\"RecurringTransactionId\" IS NOT NULL AND \"RecurringOccurrenceDate\" IS NOT NULL " +
                "AND \"ImportBatchId\" IS NULL)");
        });

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Type).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(t => t.Amount).HasPrecision(18, 2);
        builder.Property(t => t.TransactionDate).HasColumnType("date");
        builder.Property(t => t.RecurringOccurrenceDate).HasColumnType("date");
        builder.Property(t => t.Description).HasMaxLength(Transaction.DescriptionMaxLength).IsRequired();
        builder.Property(t => t.Merchant).HasMaxLength(Transaction.MerchantMaxLength);

        // PostgreSQL's xmin system column is the concurrency token (D027).
        builder.Property(t => t.Version).IsRowVersion();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Every reference pairs the id with UserId, so the database itself refuses a
        // transaction that points at another owner's account or category (rule 14). All
        // Restrict: financial history is never cascade-deleted (spec §6.3). The
        // destination and category keys are nullable; a NULL part skips the check, which
        // is what a non-transfer or a transfer needs.
        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(t => new { t.UserId, t.SourceAccountId })
            .HasPrincipalKey(a => new { a.UserId, a.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(t => new { t.UserId, t.DestinationAccountId })
            .HasPrincipalKey(a => new { a.UserId, a.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(t => new { t.UserId, t.CategoryId })
            .HasPrincipalKey(c => new { c.UserId, c.Id })
            .OnDelete(DeleteBehavior.Restrict);

        // The import that created the transaction, if any (D060). Owner-scoped like the others; a NULL batch
        // (a transaction typed in by hand) skips the check. Restrict: batches are never deleted.
        builder.HasOne<ImportBatch>()
            .WithMany()
            .HasForeignKey(t => new { t.UserId, t.ImportBatchId })
            .HasPrincipalKey(b => new { b.UserId, b.Id })
            .OnDelete(DeleteBehavior.Restrict);

        // Owner-scoped, immutable source identifier and occurrence date (D064).
        builder.HasOne<RecurringTransaction>()
            .WithMany()
            .HasForeignKey(t => new { t.UserId, t.RecurringTransactionId })
            .HasPrincipalKey(schedule => new { schedule.UserId, schedule.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(t => new { t.UserId, t.RecurringTransactionId, t.RecurringOccurrenceDate })
            .IsUnique()
            .HasFilter("\"RecurringTransactionId\" IS NOT NULL");

        // Principal and repayment identities are owner-scoped. The composite repayment
        // FK also proves the repayment belongs to the referenced debt.
        builder.HasOne<Debt>().WithMany()
            .HasForeignKey(t => new { t.UserId, t.DebtId })
            .HasPrincipalKey(debt => new { debt.UserId, debt.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<DebtRepayment>().WithMany()
            .HasForeignKey(t => new { t.UserId, t.DebtId, t.DebtRepaymentId })
            .HasPrincipalKey(repayment => new { repayment.UserId, repayment.DebtId, repayment.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(t => new { t.UserId, t.DebtId }).IsUnique()
            .HasFilter("\"DebtId\" IS NOT NULL AND \"DebtRepaymentId\" IS NULL");
        builder.HasIndex(t => new { t.UserId, t.DebtRepaymentId }).IsUnique()
            .HasFilter("\"DebtRepaymentId\" IS NOT NULL");

        // Lists and filters are always owner-scoped (D026), so every index starts with
        // UserId. EF also creates an index per foreign key above, i.e.
        // (UserId, SourceAccountId), (UserId, DestinationAccountId), (UserId, CategoryId).
        builder.HasIndex(t => new { t.UserId, t.TransactionDate });
    }
}
