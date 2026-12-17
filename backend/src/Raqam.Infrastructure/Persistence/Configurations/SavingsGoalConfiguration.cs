using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Raqam.Domain.SavingsGoals;
using Raqam.Infrastructure.Identity;

namespace Raqam.Infrastructure.Persistence.Configurations;

public class SavingsGoalConfiguration : IEntityTypeConfiguration<SavingsGoal>
{
    public void Configure(EntityTypeBuilder<SavingsGoal> builder)
    {
        builder.ToTable("SavingsGoals", table =>
        {
            table.HasCheckConstraint("CK_SavingsGoals_Target_Positive", "\"TargetAmount\" > 0");
            table.HasCheckConstraint("CK_SavingsGoals_Revision", "\"Revision\" >= 0");
        });
        builder.HasKey(goal => goal.Id);
        builder.Property(goal => goal.Id).ValueGeneratedNever();
        builder.Property(goal => goal.Name).HasMaxLength(SavingsGoal.NameMaxLength).IsRequired();
        builder.Property(goal => goal.TargetAmount).HasPrecision(18, 2);
        builder.Property(goal => goal.TargetDate).HasColumnType("date");
        builder.Property(goal => goal.Notes).HasMaxLength(SavingsGoal.NotesMaxLength);
        builder.Property(goal => goal.Version).IsRowVersion();

        // Totals and completion are always computed from complete history.
        builder.Ignore(goal => goal.SavedAmount);
        builder.Ignore(goal => goal.RemainingAmount);
        builder.Ignore(goal => goal.Status);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(goal => goal.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(goal => goal.Contributions).WithOne()
            .HasForeignKey(entry => new { entry.UserId, entry.SavingsGoalId })
            .HasPrincipalKey(goal => new { goal.UserId, goal.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(goal => goal.Contributions).HasField("_contributions")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex(goal => new { goal.UserId, goal.IsArchived, goal.TargetDate });
    }
}
