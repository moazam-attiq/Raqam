using Raqam.Application.Reports;
using Raqam.Application.Transactions;
using Raqam.Domain.Transactions;

namespace Raqam.Application.Exports;

public static class ExportFormats
{
    public static bool IsSupported(string? format) => format?.ToLowerInvariant() is "csv" or "xlsx" or "pdf";
}

/// <summary>Typed cells keep dates and money separate from untrusted text in every export format.</summary>
public sealed record ExportTable(string FileName, IReadOnlyList<string> Headings, IReadOnlyList<object?[]> Rows);

public sealed record TransactionExportQuery(string Format = "csv", DateOnly? From = null, DateOnly? To = null,
    TransactionType? Type = null, Guid? AccountId = null, Guid? CategoryId = null, string? Search = null, TransactionSort? Sort = null)
{
    public const int MaxRows = 10000;
    public TransactionQuery Filter() => new(From, To, Type, AccountId, CategoryId, Search, Sort);
}

public sealed record ReportExportQuery(string? Type = null, string Format = "csv", DateOnly From = default, DateOnly To = default,
    Guid? AccountId = null, Guid? CategoryId = null, ReportGrouping Grouping = ReportGrouping.Monthly, int? Year = null, int? Month = null)
{
    public static readonly string[] Types = ["cash-flow", "monthly-summary", "savings-trend", "category-breakdown", "account-breakdown", "budget-performance"];
    public bool IsBudget => Type == "budget-performance";
    public ReportQuery Filter() => new(From, To, AccountId, CategoryId, Grouping);
    public BudgetReportQuery BudgetFilter() => new(Year ?? 0, Month ?? 0, CategoryId);
}
