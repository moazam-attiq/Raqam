using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Raqam.Domain.Accounts;
using Raqam.Domain.Categories;
using Raqam.Domain.RecurringTransactions;
using Raqam.Infrastructure.Identity;

namespace Raqam.Infrastructure.Persistence.Configurations;

public class RecurringTransactionConfiguration : IEntityTypeConfiguration<RecurringTransaction>
{
    public void Configure(EntityTypeBuilder<RecurringTransaction> builder)
    {
        builder.ToTable("RecurringTransactions", table =>
        {
            table.HasCheckConstraint("CK_RecurringTransactions_Amount_Positive", "\"Amount\" > 0");
            table.HasCheckConstraint("CK_RecurringTransactions_Type_Valid", "\"Type\" IN ('Income', 'Expense')");
            table.HasCheckConstraint("CK_RecurringTransactions_Frequency_Valid", "\"Frequency\" IN ('Daily', 'Weekly', 'Monthly')");
            table.HasCheckConstraint("CK_RecurringTransactions_Status_Valid", "\"Status\" IN ('Active', 'Paused', 'Completed', 'Cancelled')");
            table.HasCheckConstraint("CK_RecurringTransactions_DateRange",
                "\"EndDate\" IS NULL OR \"EndDate\" >= \"StartDate\"");
            table.HasCheckConstraint("CK_RecurringTransactions_NextDate",
                "(\"Status\" IN ('Active', 'Paused') AND \"NextOccurrenceDate\" IS NOT NULL " +
                "AND \"NextOccurrenceDate\" >= \"StartDate\" AND (\"EndDate\" IS NULL OR \"NextOccurrenceDate\" <= \"EndDate\") " +
                "AND (\"LastResolvedOccurrence\" IS NULL OR \"NextOccurrenceDate\" > \"LastResolvedOccurrence\")) " +
                "OR (\"Status\" IN ('Completed', 'Cancelled') AND \"NextOccurrenceDate\" IS NULL)");
            table.HasCheckConstraint("CK_RecurringTransactions_ResolvedDate",
                "\"LastGeneratedOccurrence\" IS NULL OR (\"LastResolvedOccurrence\" IS NOT NULL " +
                "AND \"LastGeneratedOccurrence\" <= \"LastResolvedOccurrence\")");
        });

        builder.HasKey(schedule => schedule.Id);
        builder.Property(schedule => schedule.Name).HasMaxLength(RecurringTransaction.NameMaxLength).IsRequired();
        builder.Property(schedule => schedule.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(schedule => schedule.Frequency).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(schedule => schedule.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(schedule => schedule.Amount).HasPrecision(18, 2);
        builder.Property(schedule => schedule.StartDate).HasColumnType("date");
        builder.Property(schedule => schedule.EndDate).HasColumnType("date");
        builder.Property(schedule => schedule.NextOccurrenceDate).HasColumnType("date");
        builder.Property(schedule => schedule.LastResolvedOccurrence).HasColumnType("date");
        builder.Property(schedule => schedule.LastGeneratedOccurrence).HasColumnType("date");
        builder.Property(schedule => schedule.Version).IsRowVersion();

        builder.HasOne<ApplicationUser>().WithMany()
            .HasForeignKey(schedule => schedule.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Account>().WithMany()
            .HasForeignKey(schedule => new { schedule.UserId, schedule.AccountId })
            .HasPrincipalKey(account => new { account.UserId, account.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Category>().WithMany()
            .HasForeignKey(schedule => new { schedule.UserId, schedule.CategoryId })
            .HasPrincipalKey(category => new { category.UserId, category.Id })
            .OnDelete(DeleteBehavior.Restrict);

        // Ordinary lists are owner-scoped; the worker has its own due-today lookup.
        builder.HasIndex(schedule => new { schedule.UserId, schedule.Status, schedule.NextOccurrenceDate });
        builder.HasIndex(schedule => new { schedule.Status, schedule.NextOccurrenceDate });
    }
}
