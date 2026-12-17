using Raqam.Domain.Accounts;
using Raqam.Domain.Common;

namespace Raqam.Domain.Imports;

public enum ImportBatchStatus
{
    /// <summary>The file was read and its rows stored; no mapping has been applied yet.</summary>
    Uploaded,

    /// <summary>A mapping was applied; rows are evaluated and can be reviewed.</summary>
    Previewed,

    /// <summary>The approved rows became transactions.</summary>
    Confirmed,

    /// <summary>Abandoned before confirming; its rows are gone.</summary>
    Cancelled,
}

/// <summary>
/// One uploaded statement on its way into one account (spec §3.6, §6.2, D056). A batch only moves
/// Uploaded → Previewed → Confirmed, or to Cancelled from either of the first two; Confirmed and
/// Cancelled are final.
/// </summary>
public class ImportBatch
{
    public const int FileNameMaxLength = 255;
    public const int FileHashLength = 64;
    private const string DefaultFileName = "statement.csv";

    // Required by EF Core.
    private ImportBatch() { }

    public Guid Id { get; private set; }

    /// <summary>The owner. Always taken from the authenticated user, never from a payload.</summary>
    public Guid UserId { get; private set; }

    public Guid AccountId { get; private set; }
    public string OriginalFileName { get; private set; } = null!;

    /// <summary>SHA-256 of the uploaded bytes, as lowercase hex; used to warn about the same file twice.</summary>
    public string FileHash { get; private set; } = null!;

    public ImportBatchStatus Status { get; private set; }

    /// <summary>The applied mapping as JSON (see <see cref="GetMapping"/>); null until one is applied.</summary>
    public string? MappingJson { get; private set; }

    /// <summary>Data rows under the header, once a mapping is applied.</summary>
    public int TotalRows { get; private set; }

    public int ImportedRows { get; private set; }
    public int DuplicateRows { get; private set; }
    public int InvalidRows { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public DateTime? ConfirmedAtUtc { get; private set; }

    /// <summary>Optimistic-concurrency token, mapped to PostgreSQL's <c>xmin</c> (D027); it is what stops two confirms creating twice.</summary>
    public uint Version { get; private set; }

    public static ImportBatch Create(Guid userId, Account account, string? fileName, string fileHash, DateTime utcNow)
    {
        Guard.NotEmpty(userId, "Owner");
        ArgumentNullException.ThrowIfNull(account);

        if (account.UserId != userId)
            throw new DomainException("Account was not found.");

        if (account.IsArchived)
            throw new DomainException("Cannot import into an archived account.");

        if (fileHash is null || fileHash.Length != FileHashLength)
            throw new DomainException("The file could not be identified.");

        return new ImportBatch
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            AccountId = account.Id,
            OriginalFileName = CleanFileName(fileName),
            FileHash = fileHash.ToLowerInvariant(),
            Status = ImportBatchStatus.Uploaded,
            CreatedAtUtc = utcNow,
            UpdatedAtUtc = utcNow,
        };
    }

    public ImportMapping? GetMapping() => ImportMapping.FromJson(MappingJson);

    /// <summary>Records the mapping and the row counts it produced. Allowed again while the batch is not final.</summary>
    public void ApplyMapping(ImportMapping mapping, int totalRows, int invalidRows, int duplicateRows, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(mapping);
        EnsureOpen("apply a mapping to");

        MappingJson = mapping.ToJson();
        TotalRows = totalRows;
        InvalidRows = invalidRows;
        DuplicateRows = duplicateRows;
        Status = ImportBatchStatus.Previewed;
        UpdatedAtUtc = utcNow;
    }

    public void Confirm(int importedRows, DateTime utcNow)
    {
        if (Status != ImportBatchStatus.Previewed)
            throw new DomainException("Choose the columns and review the rows before confirming.");

        if (importedRows < 0)
            throw new DomainException("The number of imported rows cannot be negative.");

        ImportedRows = importedRows;
        Status = ImportBatchStatus.Confirmed;
        ConfirmedAtUtc = utcNow;
        UpdatedAtUtc = utcNow;
    }

    public void Cancel(DateTime utcNow)
    {
        EnsureOpen("cancel");

        Status = ImportBatchStatus.Cancelled;
        UpdatedAtUtc = utcNow;
    }

    private void EnsureOpen(string action)
    {
        if (Status is ImportBatchStatus.Confirmed or ImportBatchStatus.Cancelled)
            throw new DomainException($"You cannot {action} an import that is already {Status.ToString().ToLowerInvariant()}.");
    }

    /// <summary>The name without any folder, cut to the column size; a blank name becomes "statement.csv".</summary>
    private static string CleanFileName(string? fileName)
    {
        var name = fileName?.Trim() ?? string.Empty;
        var slash = Math.Max(name.LastIndexOf('/'), name.LastIndexOf('\\'));

        if (slash >= 0)
            name = name[(slash + 1)..];

        if (name.Length == 0)
            return DefaultFileName;

        return name.Length > FileNameMaxLength ? name[..FileNameMaxLength] : name;
    }
}
