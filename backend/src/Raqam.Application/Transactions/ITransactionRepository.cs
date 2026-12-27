using Raqam.Application.Reports;
using Raqam.Domain.Transactions;

namespace Raqam.Application.Transactions;

/// <summary>
/// Persistence for transactions (D025). Every method takes the owner's id and only ever
/// sees that owner's rows (D026). The balance and totals queries aggregate in the
/// database; they never load rows into memory (spec §6.4, rule 15).
/// </summary>
public interface ITransactionRepository
{
    /// <summary>The owner's transaction, tracked for changes; null if missing or someone else's.</summary>
    Task<Transaction?> FindAsync(Guid userId, Guid id, CancellationToken cancellationToken);

    /// <summary>One filtered, sorted page (read-only) plus the total number of matches.</summary>
    Task<TransactionPage> SearchAsync(Guid userId, TransactionQuery query, CancellationToken cancellationToken);

    /// <summary>Everything that moved one account, optionally only up to and including a date.</summary>
    Task<AccountMovements> GetMovementsAsync(Guid userId, Guid accountId, DateOnly? asOf, CancellationToken cancellationToken);

    /// <summary>Income and expense totals, transfers and debt movements excluded, optionally for one account and a date range.</summary>
    Task<IncomeExpenseTotals> GetTotalsAsync(
        Guid userId, DateOnly? from, DateOnly? to, Guid? accountId, CancellationToken cancellationToken);

    /// <summary>
    /// Expense totals per category for an inclusive date range (transfers and income excluded),
    /// aggregated in the database. Budgets and the dashboard's category breakdown build on it.
    /// </summary>
    Task<IReadOnlyList<CategoryTotal>> GetExpenseTotalsByCategoryAsync(
        Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken);

    /// <summary>Income and expense per calendar month inside a date range (transfers and debt movements excluded); months with no rows are absent.</summary>
    Task<IReadOnlyList<MonthlyTotal>> GetMonthlyTotalsAsync(
        Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken);

    /// <summary>
    /// What an account already holds in a date range (income and expense only), read-only and as plain values, for the
    /// import's duplicate check (D059). Bounded by the range of the file being imported.
    /// </summary>
    Task<IReadOnlyList<ExistingEntry>> GetEntriesForDuplicateCheckAsync(
        Guid userId, Guid accountId, DateOnly from, DateOnly to, CancellationToken cancellationToken);

    Task<IReadOnlyList<DailyLedgerTotal>> GetDailyLedgerTotalsAsync(Guid userId, TransactionQuery filter, CancellationToken cancellationToken);
    Task<IReadOnlyList<LedgerBreakdownTotal>> GetLedgerBreakdownAsync(Guid userId, TransactionQuery filter, BreakdownDimension dimension, CancellationToken cancellationToken);
    /// <summary>One bounded, ordered query with the same filters as SearchAsync, ignoring pagination.</summary>
    Task<IReadOnlyList<Transaction>> GetExportRowsAsync(Guid userId, TransactionQuery filter, int limit, CancellationToken cancellationToken);

    void Add(Transaction transaction);

    void Remove(Transaction transaction);

    /// <summary>Makes the next save fail with a conflict if the row changed since the client read it (D027).</summary>
    void ExpectVersion(Transaction transaction, uint version);
}

public sealed record TransactionPage(IReadOnlyList<Transaction> Items, int TotalCount);

/// <summary>Sums of what moved one account, split the way the balance formula needs (spec §6.4).</summary>
public sealed record AccountMovements(decimal Income, decimal Expense, decimal TransfersIn, decimal TransfersOut,
    decimal DebtIn = 0m, decimal DebtOut = 0m)
{
    public static AccountMovements None { get; } = new(0m, 0m, 0m, 0m);
}

public sealed record CategoryTotal(Guid CategoryId, decimal Total);

public sealed record IncomeExpenseTotals(decimal Income, decimal Expense, int TransactionCount)
{
    public static IncomeExpenseTotals None { get; } = new(0m, 0m, 0);
}

public sealed record MonthlyTotal(int Year, int Month, decimal Income, decimal Expense);

/// <summary>An existing income or expense, reduced to what a duplicate check compares.</summary>
public sealed record ExistingEntry(DateOnly Date, decimal Amount, TransactionType Type, string Description);
