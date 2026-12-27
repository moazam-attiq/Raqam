using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Raqam.Infrastructure.Persistence.Security;

/// <summary>ASP.NET Core Data Protection's encrypted XML records, never exposed by the API.</summary>
public sealed class DataProtectionKeyRecord
{
    public int Id { get; private set; }
    public string FriendlyName { get; init; } = "";
    public string Xml { get; init; } = "";
}

public sealed class DataProtectionKeyConfiguration : IEntityTypeConfiguration<DataProtectionKeyRecord>
{
    public void Configure(EntityTypeBuilder<DataProtectionKeyRecord> builder)
    {
        builder.ToTable("DataProtectionKeys");
        builder.HasKey(key => key.Id);
        builder.Property(key => key.FriendlyName).HasMaxLength(256).IsRequired();
        builder.Property(key => key.Xml).IsRequired();
    }
}
