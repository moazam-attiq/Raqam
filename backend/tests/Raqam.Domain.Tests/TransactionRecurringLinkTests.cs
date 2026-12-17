using Raqam.Domain.Categories;
using Raqam.Domain.Common;
using Raqam.Domain.RecurringTransactions;
using Raqam.Domain.Transactions;
using Xunit;

namespace Raqam.Domain.Tests;

public class TransactionRecurringLinkTests
{
    [Fact]
    public void Generated_entry_keeps_the_original_occurrence_after_editing_its_date()
    {
        var owner = TestData.NewUserId();
        var account = TestData.NewAccount(owner);
        var category = TestData.NewCategory(owner, CategoryType.Expense);
        var schedule = RecurringTransaction.Create(owner, "Rent", TransactionType.Expense, 100m, account, category,
            RecurrenceFrequency.Monthly, TestData.Today, null, TestData.Now);
        var transaction = Transaction.Create(owner, TransactionType.Expense, 100m, TestData.Today,
            account, null, category, "Rent", null, TestData.Now);

        Assert.Null(transaction.RecurringTransactionId);
        Assert.Null(transaction.RecurringOccurrenceDate);
        transaction.AttachToRecurring(schedule, TestData.Today);
        schedule.MarkGenerated(TestData.Today, TestData.Today, false, TestData.Now);

        transaction.Update(TransactionType.Expense, 120m, TestData.Today.AddDays(-1),
            account, null, category, "Edited rent", null, TestData.Later);

        Assert.Equal(schedule.Id, transaction.RecurringTransactionId);
        Assert.Equal(TestData.Today, transaction.RecurringOccurrenceDate);
        Assert.Equal(TestData.Today.AddDays(-1), transaction.TransactionDate);
        Assert.Throws<DomainException>(() => transaction.AttachToImport(Guid.NewGuid()));
        Assert.Throws<DomainException>(() => transaction.AttachToRecurring(schedule, TestData.Today));
    }

    [Fact]
    public void Rejects_a_link_for_the_wrong_date_amount_or_owner()
    {
        var owner = TestData.NewUserId();
        var account = TestData.NewAccount(owner);
        var category = TestData.NewCategory(owner, CategoryType.Expense);
        var schedule = RecurringTransaction.Create(owner, "Rent", TransactionType.Expense, 100m, account, category,
            RecurrenceFrequency.Monthly, TestData.Today, null, TestData.Now);
        Transaction Make(decimal amount) => Transaction.Create(owner, TransactionType.Expense, amount, TestData.Today,
            account, null, category, "Rent", null, TestData.Now);
        Assert.Throws<DomainException>(() => Make(100m).AttachToRecurring(schedule, TestData.Today.AddDays(1)));
        Assert.Throws<DomainException>(() => Make(99m).AttachToRecurring(schedule, TestData.Today));
        var foreignOwner = TestData.NewUserId();
        var foreign = Transaction.Create(foreignOwner, TransactionType.Expense, 100m, TestData.Today,
            TestData.NewAccount(foreignOwner), null, TestData.NewCategory(foreignOwner, CategoryType.Expense), null, null, TestData.Now);
        Assert.Throws<DomainException>(() => foreign.AttachToRecurring(schedule, TestData.Today));
    }

    [Fact]
    public void Imported_entries_cannot_be_linked_to_a_recurring_template()
    {
        var owner = TestData.NewUserId();
        var account = TestData.NewAccount(owner);
        var category = TestData.NewCategory(owner, CategoryType.Expense);
        var schedule = RecurringTransaction.Create(owner, "Rent", TransactionType.Expense, 100m, account, category,
            RecurrenceFrequency.Monthly, TestData.Today, null, TestData.Now);
        var transaction = Transaction.Create(owner, TransactionType.Expense, 100m, TestData.Today,
            account, null, category, "Rent", null, TestData.Now);
        transaction.AttachToImport(Guid.NewGuid());
        Assert.Throws<DomainException>(() => transaction.AttachToRecurring(schedule, TestData.Today));
    }
}
