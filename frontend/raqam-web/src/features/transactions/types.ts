export type TransactionType = 'Income' | 'Expense' | 'Transfer'
export type DebtMovementType = 'DebtLent' | 'DebtBorrowed' | 'DebtRepaymentReceived' | 'DebtRepaymentPaid'
export type LedgerTransactionType = TransactionType | DebtMovementType

export const ledgerTypeLabels: Record<LedgerTransactionType, string> = {
  Income: 'Income', Expense: 'Expense', Transfer: 'Transfer',
  DebtLent: 'Money lent', DebtBorrowed: 'Money borrowed',
  DebtRepaymentReceived: 'Repayment received', DebtRepaymentPaid: 'Repayment paid',
}

export const isIncoming = (type: LedgerTransactionType) =>
  type === 'Income' || type === 'DebtBorrowed' || type === 'DebtRepaymentReceived'
export const isOutgoing = (type: LedgerTransactionType) =>
  type === 'Expense' || type === 'DebtLent' || type === 'DebtRepaymentPaid'


/** One transaction as the API returns it. Amounts are JSON numbers (at most 2 decimals). */
export interface Transaction {
  id: string
  type: LedgerTransactionType
  amount: number
  /** The calendar date, "2026-05-18" (never shifted through UTC, D041). */
  transactionDate: string
  sourceAccountId: string
  destinationAccountId: string | null
  categoryId: string | null
  description: string
  merchant: string | null
  /** Immutable generation source, when present. */
  recurringTransactionId?: string | null
  recurringOccurrenceDate?: string | null
  debtId?: string | null
  debtRepaymentId?: string | null
  createdAtUtc: string
  updatedAtUtc: string
  version: number
}

export interface Paged<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export type OrdinaryTransaction = Transaction & { type: TransactionType }

/** Only the three ordinary kinds can be edited or deleted in the transaction form. */
export function isOrdinaryTransaction(transaction: Transaction): transaction is OrdinaryTransaction {
  return !transaction.debtId && (transaction.type === 'Income' || transaction.type === 'Expense' || transaction.type === 'Transfer')
}
