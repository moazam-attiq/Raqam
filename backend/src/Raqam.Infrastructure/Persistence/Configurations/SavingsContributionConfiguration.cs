using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Raqam.Domain.SavingsGoals;

namespace Raqam.Infrastructure.Persistence.Configurations;

public class SavingsContributionConfiguration : IEntityTypeConfiguration<SavingsContribution>
{
    public void Configure(EntityTypeBuilder<SavingsContribution> builder)
    {
        builder.ToTable("SavingsContributions", table =>
        {
            table.HasCheckConstraint("CK_SavingsContributions_Amount_Positive", "\"Amount\" > 0");
            table.HasCheckConstraint("CK_SavingsContributions_Kind_Shape",
                """
                ("Kind" = 'Contribution' AND "ReversesContributionId" IS NULL)
                OR ("Kind" = 'Reversal' AND "ReversesContributionId" IS NOT NULL AND "ReversesContributionId" <> "Id")
                """);
            table.HasCheckConstraint("CK_SavingsContributions_Request",
                "\"RequestId\" <> '00000000-0000-0000-0000-000000000000'");
        });
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).ValueGeneratedNever();
        builder.Property(entry => entry.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(entry => entry.Amount).HasPrecision(18, 2);
        builder.Property(entry => entry.ContributionDate).HasColumnType("date");
        builder.Property(entry => entry.Notes).HasMaxLength(SavingsGoal.NotesMaxLength);
        builder.Ignore(entry => entry.SignedEffect);

        // A reversal cannot point across an owner or goal, nor reverse twice.
        builder.HasOne<SavingsContribution>().WithMany()
            .HasForeignKey(entry => new { entry.UserId, entry.SavingsGoalId, entry.ReversesContributionId })
            .HasPrincipalKey(entry => new { entry.UserId, entry.SavingsGoalId, entry.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(entry => new { entry.UserId, entry.SavingsGoalId, entry.RequestId }).IsUnique();
        builder.HasIndex(entry => new { entry.UserId, entry.SavingsGoalId, entry.ReversesContributionId })
            .IsUnique().HasFilter("\"ReversesContributionId\" IS NOT NULL");
        builder.HasIndex(entry => new { entry.UserId, entry.SavingsGoalId, entry.ContributionDate });
    }
}
