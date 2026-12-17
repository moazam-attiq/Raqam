using Raqam.Domain.Common;

namespace Raqam.Domain.Imports;

/// <summary>
/// The column mapping remembered for one account (D058), so the next statement from the same bank is
/// pre-filled. One per owner and account. It is stored by header name as JSON; the person can still change
/// everything on screen.
/// </summary>
public class AccountImportMapping
{
    // Required by EF Core.
    private AccountImportMapping() { }

    public Guid Id { get; private set; }

    /// <summary>The owner. Always taken from the authenticated user, never from a payload.</summary>
    public Guid UserId { get; private set; }

    public Guid AccountId { get; private set; }

    /// <summary>A <see cref="SavedMapping"/> as JSON.</summary>
    public string SettingsJson { get; private set; } = null!;

    public DateTime UpdatedAtUtc { get; private set; }

    public static AccountImportMapping Create(Guid userId, Guid accountId, SavedMapping mapping, DateTime utcNow)
    {
        Guard.NotEmpty(userId, "Owner");
        Guard.NotEmpty(accountId, "Account");
        ArgumentNullException.ThrowIfNull(mapping);

        return new AccountImportMapping
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            AccountId = accountId,
            SettingsJson = mapping.ToJson(),
            UpdatedAtUtc = utcNow,
        };
    }

    public void Replace(SavedMapping mapping, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(mapping);

        SettingsJson = mapping.ToJson();
        UpdatedAtUtc = utcNow;
    }

    public SavedMapping? GetMapping() => SavedMapping.FromJson(SettingsJson);
}
