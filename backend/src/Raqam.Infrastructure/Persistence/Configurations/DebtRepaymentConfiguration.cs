using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Raqam.Domain.Accounts;
using Raqam.Domain.Debts;

namespace Raqam.Infrastructure.Persistence.Configurations;

public class DebtRepaymentConfiguration : IEntityTypeConfiguration<DebtRepayment>
{
    public void Configure(EntityTypeBuilder<DebtRepayment> builder)
    {
        builder.ToTable("DebtRepayments", table =>
        {
            table.HasCheckConstraint("CK_DebtRepayments_Amount_Positive", "\"Amount\" > 0");
            table.HasCheckConstraint("CK_DebtRepayments_Request", "\"RequestId\" <> '00000000-0000-0000-0000-000000000000'");
        });
        builder.HasKey(repayment => repayment.Id);
        builder.Property(repayment => repayment.Id).ValueGeneratedNever();
        builder.Property(repayment => repayment.Amount).HasPrecision(18, 2);
        builder.Property(repayment => repayment.RepaymentDate).HasColumnType("date");
        builder.Property(repayment => repayment.Notes).HasMaxLength(Debt.NotesMaxLength);
        builder.HasOne<Account>().WithMany()
            .HasForeignKey(repayment => new { repayment.UserId, repayment.AccountId })
            .HasPrincipalKey(account => new { account.UserId, account.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(repayment => new { repayment.UserId, repayment.DebtId, repayment.RequestId }).IsUnique();
        builder.HasIndex(repayment => new { repayment.UserId, repayment.DebtId, repayment.RepaymentDate });
    }
}
