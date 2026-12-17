using Raqam.Application.Accounts;
using Raqam.Application.Categories;
using Raqam.Application.Common;
using Raqam.Application.Ledger;
using Raqam.Application.Transactions;
using Raqam.Domain.Accounts;
using Raqam.Domain.Categories;
using Raqam.Domain.RecurringTransactions;
using Raqam.Domain.Transactions;

namespace Raqam.Application.RecurringTransactions;

/// <summary>Authenticated owner's recurring templates and explicit occurrence review commands.</summary>
public class RecurringTransactionService(
    IRecurringTransactionRepository schedules,
    IAccountRepository accounts,
    ICategoryRepository categories,
    ITransactionRepository transactions,
    RecurringOccurrenceGenerator generator,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider clock)
{
    public async Task<IReadOnlyList<RecurringTransactionResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var list = await schedules.ListAsync(currentUser.UserId, cancellationToken);
        return await RespondAsync(list, cancellationToken);
    }

    public async Task<RecurringTransactionResponse> GetAsync(Guid id, CancellationToken cancellationToken) =>
        (await RespondAsync([await FindAsync(id, cancellationToken)], cancellationToken))[0];

    public async Task<RecurringTransactionResponse> CreateAsync(
        CreateRecurringTransactionRequest request, CancellationToken cancellationToken)
    {
        var (account, category) = await LoadReferencesAsync(request.AccountId, request.CategoryId, cancellationToken);
        var schedule = RecurringTransaction.Create(currentUser.UserId, request.Name, request.Type!.Value,
            request.Amount, account, category, request.Frequency!.Value, request.StartDate, request.EndDate, Now());

        schedules.Add(schedule);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return schedule.ToResponse(RecurringClock.Today(clock));
    }

    public async Task<RecurringTransactionResponse> UpdateAsync(
        Guid id, UpdateRecurringTransactionRequest request, CancellationToken cancellationToken)
    {
        var schedule = await FindAsync(id, cancellationToken);
        EnsureVersion(schedule, request.Version);
        var (account, category) = await LoadReferencesAsync(request.AccountId, request.CategoryId, cancellationToken);

        schedule.Update(request.Name, request.Type!.Value, request.Amount, account, category,
            request.Frequency!.Value, request.StartDate, request.EndDate, Now());

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return schedule.ToResponse(RecurringClock.Today(clock));
    }

    public Task<RecurringTransactionResponse> PauseAsync(Guid id, RecurringLifecycleRequest request, CancellationToken cancellationToken) =>
        ChangeStatusAsync(id, request.Version, (schedule, now) => schedule.Pause(now), cancellationToken);

    public Task<RecurringTransactionResponse> ResumeAsync(Guid id, RecurringLifecycleRequest request, CancellationToken cancellationToken) =>
        ChangeStatusAsync(id, request.Version, (schedule, now) => schedule.Resume(now), cancellationToken);

    public Task<RecurringTransactionResponse> CancelAsync(Guid id, RecurringLifecycleRequest request, CancellationToken cancellationToken) =>
        ChangeStatusAsync(id, request.Version, (schedule, now) => schedule.Cancel(now), cancellationToken);

    public Task<RecurringOccurrenceResult> GenerateAsync(
        Guid id, ResolveRecurringOccurrenceRequest request, CancellationToken cancellationToken) =>
        generator.GenerateApprovedAsync(currentUser.UserId, id, request, cancellationToken);

    public Task<RecurringOccurrenceResult> SkipAsync(
        Guid id, ResolveRecurringOccurrenceRequest request, CancellationToken cancellationToken) =>
        generator.SkipApprovedAsync(currentUser.UserId, id, request, cancellationToken);

    private async Task<RecurringTransactionResponse> ChangeStatusAsync(
        Guid id, uint version, Action<RecurringTransaction, DateTime> change, CancellationToken cancellationToken)
    {
        var schedule = await FindAsync(id, cancellationToken);
        EnsureVersion(schedule, version);
        change(schedule, Now());
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return schedule.ToResponse(RecurringClock.Today(clock));
    }

    /// <summary>
    /// Explain a currently blocked due date from live owner-scoped account/category and
    /// ledger data. No failure record or financial details are persisted or logged. This
    /// is only guidance; generation always repeats the real domain and balance checks.
    /// Read balances once per distinct due expense account, not once per schedule.
    /// </summary>
    private async Task<IReadOnlyList<RecurringTransactionResponse>> RespondAsync(
        IReadOnlyList<RecurringTransaction> list, CancellationToken cancellationToken)
    {
        var today = RecurringClock.Today(clock);
        var due = list.Where(schedule => schedule.Status == RecurringStatus.Active
            && schedule.NextOccurrenceDate is { } next && next <= today).ToList();

        if (due.Count == 0)
            return list.Select(schedule => schedule.ToResponse(today)).ToList();

        var ownerId = currentUser.UserId;
        var ownedAccounts = (await accounts.ListAsync(ownerId, true, cancellationToken)).ToDictionary(account => account.Id);
        var ownedCategories = (await categories.ListAsync(ownerId, true, null, cancellationToken)).ToDictionary(category => category.Id);
        var balances = new Dictionary<Guid, decimal>();
        var reasons = new Dictionary<Guid, RecurringBlockReason>();
        foreach (var schedule in due)
        {
            if (!ownedAccounts.TryGetValue(schedule.AccountId, out var account) || account.IsArchived)
            {
                reasons[schedule.Id] = RecurringBlockReason.AccountUnavailable;
                continue;
            }
            if (!ownedCategories.TryGetValue(schedule.CategoryId, out var category) || category.IsArchived)
            {
                reasons[schedule.Id] = RecurringBlockReason.CategoryUnavailable;
                continue;
            }
            if (category.Type != (schedule.Type == TransactionType.Income ? CategoryType.Income : CategoryType.Expense))
            {
                reasons[schedule.Id] = RecurringBlockReason.CategoryMismatch;
                continue;
            }
            if (schedule.Type != TransactionType.Expense)
                continue;

            if (!balances.TryGetValue(account.Id, out var balance))
            {
                var movements = await transactions.GetMovementsAsync(ownerId, account.Id, null, cancellationToken);
                balance = AccountBalance.Of(account, movements);
                balances[account.Id] = balance;
            }
            if (balance < schedule.Amount)
                reasons[schedule.Id] = RecurringBlockReason.InsufficientBalance;
        }

        return list.Select(schedule => schedule.ToResponse(today,
            reasons.TryGetValue(schedule.Id, out var reason) ? reason : null)).ToList();
    }

    private Task<RecurringTransaction?> FindOwnedAsync(Guid id, CancellationToken cancellationToken) =>
        schedules.FindAsync(currentUser.UserId, id, cancellationToken);

    private async Task<RecurringTransaction> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await FindOwnedAsync(id, cancellationToken)
            ?? throw new NotFoundException("Recurring transaction was not found.");

    private async Task<(Account, Category)> LoadReferencesAsync(
        Guid accountId, Guid categoryId, CancellationToken cancellationToken)
    {
        var account = await accounts.FindAsync(currentUser.UserId, accountId, cancellationToken)
            ?? throw new NotFoundException("Account was not found.");
        var category = await categories.FindAsync(currentUser.UserId, categoryId, cancellationToken)
            ?? throw new NotFoundException("Category was not found.");
        return (account, category);
    }

    internal static void EnsureVersion(RecurringTransaction schedule, uint version)
    {
        // Compare before editing. The tracked xmin also protects against a concurrent save
        // that happens after this check.
        if (schedule.Version != version)
            throw new ConflictException("This recurring transaction changed. Reload it and try again.");
    }

    private DateTime Now() => clock.GetUtcNow().UtcDateTime;
}
