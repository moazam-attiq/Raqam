namespace Raqam.Domain.Transactions;

/// <summary>
/// Ledger kinds (spec §3.2, D069). The type, not the sign of the amount,
/// gives the financial direction. Stored as strings in the database.
/// </summary>
public enum TransactionType
{
    Income,
    Expense,
    Transfer,
    // Protected single-account movements created only through the debt aggregate.
    DebtLent,
    DebtBorrowed,
    DebtRepaymentReceived,
    DebtRepaymentPaid,
}
