using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Raqam.Domain.Transactions;

namespace Raqam.Domain.Imports;

/// <summary>
/// The identity of a statement line for duplicate detection (D059): account, date, amount, direction, the
/// description with spaces collapsed and lowercase, and the reference when there is one. Date and amount
/// alone are never enough.
/// </summary>
public static class ImportFingerprint
{
    /// <summary>Spaces collapsed, trimmed and lowercase, so "COFFEE  SHOP " equals "coffee shop".</summary>
    public static string Normalize(string? text) =>
        string.IsNullOrWhiteSpace(text) ? string.Empty : ImportRowEvaluator.Collapse(text).ToLowerInvariant();

    public static string Compute(
        Guid accountId, DateOnly date, decimal amount, TransactionType type, string description, string? reference)
    {
        const char separator = '\u001f';

        var input = string.Join(
            separator,
            accountId.ToString("N"),
            date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            amount.ToString("0.00", CultureInfo.InvariantCulture),
            type.ToString(),
            Normalize(description),
            Normalize(reference));

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(input))).ToLowerInvariant();
    }
}
