using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Raqam.Domain.Accounts;
using Raqam.Domain.Debts;
using Raqam.Infrastructure.Identity;

namespace Raqam.Infrastructure.Persistence.Configurations;

public class DebtConfiguration : IEntityTypeConfiguration<Debt>
{
    public void Configure(EntityTypeBuilder<Debt> builder)
    {
        builder.ToTable("Debts", table =>
        {
            table.HasCheckConstraint("CK_Debts_Amount_Positive", "\"OriginalAmount\" > 0");
            table.HasCheckConstraint("CK_Debts_Direction_Valid", "\"Direction\" IN ('Lent', 'Borrowed')");
            table.HasCheckConstraint("CK_Debts_DueDate", "\"DueDate\" IS NULL OR \"DueDate\" >= \"TransactionDate\"");
            table.HasCheckConstraint("CK_Debts_Revision", "\"Revision\" >= 0");
            table.HasCheckConstraint("CK_Debts_Request", "\"RequestId\" <> '00000000-0000-0000-0000-000000000000'");
        });
        builder.HasKey(debt => debt.Id);
        builder.Property(debt => debt.Id).ValueGeneratedNever();
        builder.Property(debt => debt.Direction).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(debt => debt.PersonName).HasMaxLength(Debt.PersonNameMaxLength).IsRequired();
        builder.Property(debt => debt.OriginalAmount).HasPrecision(18, 2);
        builder.Property(debt => debt.TransactionDate).HasColumnType("date");
        builder.Property(debt => debt.DueDate).HasColumnType("date");
        builder.Property(debt => debt.Notes).HasMaxLength(Debt.NotesMaxLength);
        builder.Property(debt => debt.CreationMetadataFingerprint).HasMaxLength(64).IsRequired();
        builder.Property(debt => debt.Version).IsRowVersion();

        builder.Ignore(debt => debt.RepaidAmount);
        builder.Ignore(debt => debt.OutstandingAmount);
        builder.Ignore(debt => debt.Status);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(debt => debt.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Account>().WithMany()
            .HasForeignKey(debt => new { debt.UserId, debt.AccountId })
            .HasPrincipalKey(account => new { account.UserId, account.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(debt => debt.Repayments).WithOne()
            .HasForeignKey(repayment => new { repayment.UserId, repayment.DebtId })
            .HasPrincipalKey(debt => new { debt.UserId, debt.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(debt => debt.Repayments).HasField("_repayments")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex(debt => new { debt.UserId, debt.RequestId }).IsUnique();
        builder.HasIndex(debt => new { debt.UserId, debt.Direction, debt.DueDate });
    }
}
