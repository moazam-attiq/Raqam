using Raqam.Application.Reports;
using Microsoft.EntityFrameworkCore;
using Raqam.Application.Transactions;
using Raqam.Domain.Transactions;

namespace Raqam.Infrastructure.Persistence.Repositories;

public class TransactionRepository(RaqamDbContext db) : ITransactionRepository
{
    public Task<Transaction?> FindAsync(Guid userId, Guid id, CancellationToken cancellationToken) =>
        db.Transactions.FirstOrDefaultAsync(t => t.UserId == userId && t.Id == id, cancellationToken);

    public async Task<TransactionPage> SearchAsync(
        Guid userId, TransactionQuery filter, CancellationToken cancellationToken)
    {
        var query = Filter(userId, filter);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await Order(query, filter.Sort)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);
        return new TransactionPage(items, totalCount);
    }

    private IQueryable<Transaction> Filter(Guid userId, TransactionQuery filter)
    {
        var query = db.Transactions.AsNoTracking().Where(t => t.UserId == userId);

        if (filter.From is { } from)
            query = query.Where(t => t.TransactionDate >= from);

        if (filter.To is { } to)
            query = query.Where(t => t.TransactionDate <= to);

        if (filter.Type is { } type)
            query = query.Where(t => t.Type == type);

        // Either side of a transfer counts, so an account's history shows money in and out.
        if (filter.AccountId is { } accountId)
            query = query.Where(t => t.SourceAccountId == accountId || t.DestinationAccountId == accountId);

        // A top-level category also matches its subcategories (D036).
        if (filter.CategoryId is { } categoryId)
        {
            var childIds = db.Categories
                .Where(c => c.UserId == userId && c.ParentCategoryId == categoryId)
                .Select(c => c.Id);

            query = query.Where(t =>
                t.CategoryId == categoryId ||
                (t.CategoryId != null && childIds.Contains(t.CategoryId.Value)));
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            // The escape character is stated explicitly (ESCAPE '\') rather than relying on
            // PostgreSQL's default, so the escaping in EscapeLike is guaranteed to apply.
            var pattern = $"%{EscapeLike(filter.Search.Trim())}%";
            query = query.Where(t =>
                EF.Functions.ILike(t.Description, pattern, "\\") ||
                (t.Merchant != null && EF.Functions.ILike(t.Merchant, pattern, "\\")));
        }

        return query;
    }

    private static IOrderedQueryable<Transaction> Order(IQueryable<Transaction> query, TransactionSort? sort)
    {
        // The final Id tie-break keeps paging stable when sort keys are equal.
        var ordered = sort switch
        {
            TransactionSort.DateAsc => query.OrderBy(t => t.TransactionDate).ThenBy(t => t.CreatedAtUtc),
            TransactionSort.AmountDesc => query.OrderByDescending(t => t.Amount).ThenByDescending(t => t.TransactionDate),
            TransactionSort.AmountAsc => query.OrderBy(t => t.Amount).ThenByDescending(t => t.TransactionDate),
            _ => query.OrderByDescending(t => t.TransactionDate).ThenByDescending(t => t.CreatedAtUtc),
        };

        return ordered.ThenBy(t => t.Id);
    }

    public async Task<IReadOnlyList<DailyLedgerTotal>> GetDailyLedgerTotalsAsync(Guid userId, TransactionQuery filter, CancellationToken cancellationToken) =>
        await Filter(userId, filter).GroupBy(t => new { t.TransactionDate, t.Type })
            .Select(g => new DailyLedgerTotal(g.Key.TransactionDate, g.Key.Type, g.Sum(t => t.Amount), g.Count()))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LedgerBreakdownTotal>> GetLedgerBreakdownAsync(Guid userId, TransactionQuery filter, BreakdownDimension dimension, CancellationToken cancellationToken)
    {
        var ordinary = Filter(userId, filter).Where(t => t.Type == TransactionType.Income || t.Type == TransactionType.Expense);
        // The source account is the only account on an ordinary income or expense.
        return dimension == BreakdownDimension.Category
            ? await ordinary.GroupBy(t => new { Id = t.CategoryId!.Value, t.Type })
                .Select(g => new LedgerBreakdownTotal(g.Key.Id, g.Key.Type, g.Sum(t => t.Amount))).ToListAsync(cancellationToken)
            : await ordinary.GroupBy(t => new { Id = t.SourceAccountId, t.Type })
                .Select(g => new LedgerBreakdownTotal(g.Key.Id, g.Key.Type, g.Sum(t => t.Amount))).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Transaction>> GetExportRowsAsync(Guid userId, TransactionQuery filter, int limit, CancellationToken cancellationToken) =>
        await Order(Filter(userId, filter), filter.Sort).Take(limit).ToListAsync(cancellationToken);

    public async Task<AccountMovements> GetMovementsAsync(
        Guid userId, Guid accountId, DateOnly? asOf, CancellationToken cancellationToken)
    {
        var query = db.Transactions
            .AsNoTracking()
            .Where(t => t.UserId == userId && (t.SourceAccountId == accountId || t.DestinationAccountId == accountId));

        if (asOf is { } date)
            query = query.Where(t => t.TransactionDate <= date);

        // One aggregate query. These six sums are the SQL form of Transaction.SignedEffectOn.
        var movements = await query
            .GroupBy(t => t.UserId)
            .Select(g => new AccountMovements(
                g.Sum(t => t.Type == TransactionType.Income && t.SourceAccountId == accountId ? t.Amount : 0m),
                g.Sum(t => t.Type == TransactionType.Expense && t.SourceAccountId == accountId ? t.Amount : 0m),
                g.Sum(t => t.Type == TransactionType.Transfer && t.DestinationAccountId == accountId ? t.Amount : 0m),
                g.Sum(t => t.Type == TransactionType.Transfer && t.SourceAccountId == accountId ? t.Amount : 0m),
                g.Sum(t => (t.Type == TransactionType.DebtBorrowed || t.Type == TransactionType.DebtRepaymentReceived) && t.SourceAccountId == accountId ? t.Amount : 0m),
                g.Sum(t => (t.Type == TransactionType.DebtLent || t.Type == TransactionType.DebtRepaymentPaid) && t.SourceAccountId == accountId ? t.Amount : 0m)))
            .SingleOrDefaultAsync(cancellationToken);

        return movements ?? AccountMovements.None;
    }

    public async Task<IReadOnlyList<CategoryTotal>> GetExpenseTotalsByCategoryAsync(
        Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
        await db.Transactions
            .AsNoTracking()
            .Where(t => t.UserId == userId
                && t.Type == TransactionType.Expense
                && t.TransactionDate >= from
                && t.TransactionDate <= to)
            .GroupBy(t => t.CategoryId!.Value)
            .Select(g => new CategoryTotal(g.Key, g.Sum(t => t.Amount)))
            .ToListAsync(cancellationToken);

    public async Task<IncomeExpenseTotals> GetTotalsAsync(
        Guid userId, DateOnly? from, DateOnly? to, Guid? accountId, CancellationToken cancellationToken)
    {
        // Only genuine income/expense rows count, not transfers or debt (D069).
        var query = db.Transactions
            .AsNoTracking()
            .Where(t => t.UserId == userId && (t.Type == TransactionType.Income || t.Type == TransactionType.Expense));

        if (from is { } fromDate)
            query = query.Where(t => t.TransactionDate >= fromDate);

        if (to is { } toDate)
            query = query.Where(t => t.TransactionDate <= toDate);

        // Income and expense have only a source account.
        if (accountId is { } id)
            query = query.Where(t => t.SourceAccountId == id);

        var totals = await query
            .GroupBy(t => t.UserId)
            .Select(g => new IncomeExpenseTotals(
                g.Sum(t => t.Type == TransactionType.Income ? t.Amount : 0m),
                g.Sum(t => t.Type == TransactionType.Expense ? t.Amount : 0m),
                g.Count()))
            .SingleOrDefaultAsync(cancellationToken);

        return totals ?? IncomeExpenseTotals.None;
    }

    public async Task<IReadOnlyList<MonthlyTotal>> GetMonthlyTotalsAsync(
        Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        // Transfers and debt movements are excluded (D069). One grouped query, never rows in memory.
        return await db.Transactions
            .AsNoTracking()
            .Where(t => t.UserId == userId
                && (t.Type == TransactionType.Income || t.Type == TransactionType.Expense)
                && t.TransactionDate >= from
                && t.TransactionDate <= to)
            .GroupBy(t => new { t.TransactionDate.Year, t.TransactionDate.Month })
            .Select(g => new MonthlyTotal(
                g.Key.Year,
                g.Key.Month,
                g.Sum(t => t.Type == TransactionType.Income ? t.Amount : 0m),
                g.Sum(t => t.Type == TransactionType.Expense ? t.Amount : 0m)))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ExistingEntry>> GetEntriesForDuplicateCheckAsync(
        Guid userId, Guid accountId, DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
        await db.Transactions
            .AsNoTracking()
            .Where(t => t.UserId == userId
                && t.SourceAccountId == accountId
                && (t.Type == TransactionType.Income || t.Type == TransactionType.Expense)
                && t.TransactionDate >= from
                && t.TransactionDate <= to)
            .Select(t => new ExistingEntry(t.TransactionDate, t.Amount, t.Type, t.Description))
            .ToListAsync(cancellationToken);

    public void Add(Transaction transaction) => db.Transactions.Add(transaction);

    public void Remove(Transaction transaction) => db.Transactions.Remove(transaction);

    public void ExpectVersion(Transaction transaction, uint version) =>
        db.Entry(transaction).Property(t => t.Version).OriginalValue = version;

    /// <summary>Escapes LIKE wildcards so a search for "50%" matches the text, not everything.</summary>
    private static string EscapeLike(string text) =>
        text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
