using Raqam.Domain.Categories;
using Raqam.Domain.Common;
using Raqam.Domain.Transactions;
using Xunit;

namespace Raqam.Domain.Tests;

public class TransactionImportLinkTests
{
    private static Transaction NewExpense()
    {
        var userId = TestData.NewUserId();
        var account = TestData.NewAccount(userId);
        var category = TestData.NewCategory(userId, CategoryType.Expense);

        return Transaction.Create(
            userId, TransactionType.Expense, 100m, TestData.Today, account, null, category, "Coffee", null, TestData.Now);
    }

    [Fact]
    public void A_transaction_typed_in_by_hand_has_no_import()
    {
        Assert.Null(NewExpense().ImportBatchId);
    }

    [Fact]
    public void A_transaction_can_be_linked_to_the_import_that_made_it()
    {
        var transaction = NewExpense();
        var batchId = Guid.NewGuid();

        transaction.AttachToImport(batchId);

        Assert.Equal(batchId, transaction.ImportBatchId);
    }

    [Fact]
    public void An_empty_import_id_is_refused()
    {
        Assert.Throws<DomainException>(() => NewExpense().AttachToImport(Guid.Empty));
    }
}
