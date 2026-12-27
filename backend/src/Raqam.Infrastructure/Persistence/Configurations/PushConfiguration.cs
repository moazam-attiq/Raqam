using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Raqam.Application.PushNotifications;
using Raqam.Domain.Notifications;
using Raqam.Domain.PushNotifications;
using Raqam.Infrastructure.Identity;

namespace Raqam.Infrastructure.Persistence.Configurations;

public sealed class PushSubscriptionConfiguration : IEntityTypeConfiguration<PushSubscription>
{
    public void Configure(EntityTypeBuilder<PushSubscription> builder)
    {
        builder.ToTable("PushSubscriptions", table =>
            table.HasCheckConstraint("CK_PushSubscriptions_Time", "\"UpdatedAtUtc\" >= \"RegisteredAtUtc\""));
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.EndpointHash).HasMaxLength(64).IsRequired();
        builder.Property(s => s.ProtectedCredentials).HasMaxLength(BrowserPushValidation.ProtectedCredentialsMaxLength).IsRequired();
        builder.HasIndex(s => s.EndpointHash).IsUnique();
        builder.HasIndex(s => s.UserId);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class PushDeliveryConfiguration : IEntityTypeConfiguration<PushDelivery>
{
    public void Configure(EntityTypeBuilder<PushDelivery> builder)
    {
        builder.ToTable("PushDeliveries", table =>
        {
            table.HasCheckConstraint("CK_PushDeliveries_Attempts", "\"Attempts\" BETWEEN 0 AND 5");
            table.HasCheckConstraint("CK_PushDeliveries_Completion", "\"DeliveredAtUtc\" IS NULL OR (\"CompletedAtUtc\" IS NOT NULL AND \"DeliveredAtUtc\" = \"CompletedAtUtc\")");
        });
        builder.HasKey(d => new { d.SubscriptionId, d.NotificationId });
        builder.HasOne<PushSubscription>().WithMany().HasForeignKey(d => d.SubscriptionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Notification>().WithMany().HasForeignKey(d => d.NotificationId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(d => new { d.CompletedAtUtc, d.NextAttemptAtUtc });
    }
}
