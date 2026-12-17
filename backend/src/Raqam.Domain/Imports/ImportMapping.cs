using System.Text.Json;
using System.Text.Json.Serialization;
using Raqam.Domain.Common;

namespace Raqam.Domain.Imports;

/// <summary>How the statement states each amount (D057).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AmountLayout
{
    /// <summary>One column; negative is an expense and positive is income (or the other way round with <see cref="ImportMapping.InvertSign"/>).</summary>
    Signed,

    /// <summary>Two columns; a debit is an expense and a credit is income.</summary>
    DebitCredit,
}

/// <summary>
/// Which statement column means what, and how its dates and amounts are written (D057). Columns are
/// 0-based positions; the header row is the 1-based record number in the file. Anything not chosen yet is
/// null, so the same record also carries a partly filled mapping (a saved one found in a new file, D058);
/// <see cref="EnsureComplete"/> says whether it is ready to evaluate rows.
/// </summary>
public sealed record ImportMapping(
    int HeaderRow,
    int? DateColumn,
    string? DateFormat,
    int? DescriptionColumn,
    int? ReferenceColumn,
    AmountLayout AmountLayout,
    int? AmountColumn,
    int? DebitColumn,
    int? CreditColumn,
    bool InvertSign,
    char DecimalSeparator)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    public void EnsureComplete(int columnCount)
    {
        if (HeaderRow < 1)
            throw new DomainException("The header row must be 1 or more.");

        var used = new List<int>();

        used.Add(Required(DateColumn, "date", columnCount));

        if (!DateFormats.IsSupported(DateFormat))
            throw new DomainException("Choose how the dates are written.");

        used.Add(Required(DescriptionColumn, "description", columnCount));

        if (ReferenceColumn is { } reference)
            used.Add(Required(reference, "reference", columnCount));

        if (AmountLayout == AmountLayout.Signed)
        {
            used.Add(Required(AmountColumn, "amount", columnCount));
        }
        else
        {
            used.Add(Required(DebitColumn, "debit", columnCount));
            used.Add(Required(CreditColumn, "credit", columnCount));
        }

        if (used.Distinct().Count() != used.Count)
            throw new DomainException("Each field needs its own column.");

        if (DecimalSeparator != '.' && DecimalSeparator != ',')
            throw new DomainException("The decimal mark must be a full stop or a comma.");
    }

    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);

    public static ImportMapping? FromJson(string? json) =>
        string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<ImportMapping>(json, JsonOptions);

    private static int Required(int? column, string field, int columnCount)
    {
        if (column is not { } value)
            throw new DomainException($"Choose the {field} column.");

        if (value < 0 || value >= columnCount)
            throw new DomainException($"The {field} column is not in the file.");

        return value;
    }
}

/// <summary>
/// A mapping kept per account (D058). Columns are remembered by header name, so a bank that reorders its
/// columns still matches.
/// </summary>
public sealed record SavedMapping(
    int HeaderRow,
    string? DateColumn,
    string? DateFormat,
    string? DescriptionColumn,
    string? ReferenceColumn,
    AmountLayout AmountLayout,
    string? AmountColumn,
    string? DebitColumn,
    string? CreditColumn,
    bool InvertSign,
    char DecimalSeparator)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    public static SavedMapping From(ImportMapping mapping, IReadOnlyList<string> header)
    {
        ArgumentNullException.ThrowIfNull(mapping);
        ArgumentNullException.ThrowIfNull(header);

        string? Name(int? index) =>
            index is { } i && i >= 0 && i < header.Count && !string.IsNullOrWhiteSpace(header[i])
                ? header[i].Trim()
                : null;

        return new SavedMapping(
            mapping.HeaderRow,
            Name(mapping.DateColumn),
            mapping.DateFormat,
            Name(mapping.DescriptionColumn),
            Name(mapping.ReferenceColumn),
            mapping.AmountLayout,
            Name(mapping.AmountColumn),
            Name(mapping.DebitColumn),
            Name(mapping.CreditColumn),
            mapping.InvertSign,
            mapping.DecimalSeparator);
    }

    /// <summary>The mapping with every remembered column that exists in this header filled in; the rest stay null.</summary>
    public ImportMapping Resolve(IReadOnlyList<string> header)
    {
        ArgumentNullException.ThrowIfNull(header);

        int? Find(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return null;

            for (var i = 0; i < header.Count; i++)
            {
                if (string.Equals(header[i].Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase))
                    return i;
            }

            return null;
        }

        return new ImportMapping(
            HeaderRow,
            Find(DateColumn),
            DateFormat,
            Find(DescriptionColumn),
            Find(ReferenceColumn),
            AmountLayout,
            Find(AmountColumn),
            Find(DebitColumn),
            Find(CreditColumn),
            InvertSign,
            DecimalSeparator);
    }

    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);

    public static SavedMapping? FromJson(string? json) =>
        string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<SavedMapping>(json, JsonOptions);
}

/// <summary>Finds the header line of a statement that starts with a few lines of account details (D057).</summary>
public static class ImportHeader
{
    /// <summary>
    /// The first record (1-based) that has as many filled cells as the widest of the first 30 records, at least two.
    /// Returns 1 when no record qualifies.
    /// </summary>
    public static int Guess(IReadOnlyList<IReadOnlyList<string>> records)
    {
        ArgumentNullException.ThrowIfNull(records);

        var window = Math.Min(records.Count, 30);
        var widest = 0;

        for (var i = 0; i < window; i++)
            widest = Math.Max(widest, Filled(records[i]));

        if (widest < 2)
            return 1;

        for (var i = 0; i < window; i++)
        {
            if (Filled(records[i]) == widest)
                return i + 1;
        }

        return 1;
    }

    private static int Filled(IReadOnlyList<string> record) => record.Count(cell => !string.IsNullOrWhiteSpace(cell));
}
