using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Raqam.Domain.Accounts;
using Raqam.Domain.Imports;
using Raqam.Infrastructure.Identity;

namespace Raqam.Infrastructure.Persistence.Configurations;

public class AccountImportMappingConfiguration : IEntityTypeConfiguration<AccountImportMapping>
{
    public void Configure(EntityTypeBuilder<AccountImportMapping> builder)
    {
        builder.ToTable("AccountImportMappings");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.SettingsJson).HasColumnType("jsonb").IsRequired();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(m => new { m.UserId, m.AccountId })
            .HasPrincipalKey(a => new { a.UserId, a.Id })
            .OnDelete(DeleteBehavior.Restrict);

        // One remembered mapping per owner and account (D058). This index also serves the lookup by account.
        builder.HasIndex(m => new { m.UserId, m.AccountId }).IsUnique();
    }
}
