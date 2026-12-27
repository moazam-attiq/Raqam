using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Raqam.Domain.Notifications;
using Raqam.Infrastructure.Identity;

namespace Raqam.Infrastructure.Persistence.Configurations;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications", table =>
        {
            table.HasCheckConstraint("CK_Notifications_Type", "\"Type\" IN ('BudgetWarning', 'BudgetLimit', 'RecurringUpcoming', 'DebtDue', 'DebtOverdue', 'SavingsMilestone')");
            table.HasCheckConstraint("CK_Notifications_ReadTime", "\"ReadAtUtc\" IS NULL OR \"ReadAtUtc\" >= \"CreatedAtUtc\"");
            table.HasCheckConstraint("CK_Notifications_RelatedEntity", "\"RelatedEntityId\" <> '00000000-0000-0000-0000-000000000000'");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(Notification.TitleMaxLength).IsRequired();
        builder.Property(x => x.Message).HasMaxLength(Notification.MessageMaxLength).IsRequired();
        builder.Property(x => x.DeduplicationKey).HasMaxLength(Notification.KeyMaxLength).IsRequired();
        builder.Ignore(x => x.IsRead);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.UserId, x.DeduplicationKey }).IsUnique();
        builder.HasIndex(x => new { x.UserId, x.CreatedAtUtc, x.Id });
        builder.HasIndex(x => new { x.UserId, x.ReadAtUtc, x.CreatedAtUtc });
    }
}

public sealed class NotificationPreferenceConfiguration : IEntityTypeConfiguration<NotificationPreference>
{
    public void Configure(EntityTypeBuilder<NotificationPreference> builder)
    {
        builder.ToTable("NotificationPreferences", table =>
        {
            table.HasCheckConstraint("CK_NotificationPreferences_BudgetPercent", "\"BudgetWarningPercent\" BETWEEN 1 AND 99");
            table.HasCheckConstraint("CK_NotificationPreferences_SavingsPercent", "\"SavingsMilestonePercent\" BETWEEN 1 AND 99");
            table.HasCheckConstraint("CK_NotificationPreferences_RecurringDays", "\"RecurringLeadDays\" BETWEEN 0 AND 30");
            table.HasCheckConstraint("CK_NotificationPreferences_DebtDays", "\"DebtLeadDays\" BETWEEN 0 AND 30");
            table.HasCheckConstraint("CK_NotificationPreferences_Time", "\"UpdatedAtUtc\" >= \"CreatedAtUtc\"");
        });
        builder.HasKey(x => x.UserId);
        builder.Property(x => x.UserId).ValueGeneratedNever();
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
