import { useQueryClient } from '@tanstack/react-query'
import { useNavigate } from 'react-router'
import type { Account } from '@/features/accounts/accounts-api'
import { FinanceFormDialog, type Field, type Values } from '@/features/financial-planning/FinanceFormDialog'
import { optional } from '@/features/financial-planning/planning-form-values'
import { refreshDebts } from '@/features/financial-planning/finance-cache'
import { pakistanToday } from '@/features/recurring-transactions/recurring-display'
import { formatPkr, parseAmount } from '@/lib/money'
import { debtKeys, debtsApi, type Debt, type DebtDirection } from './debts-api'

const person: Field = { name: 'personName', label: 'Person or organisation', kind: 'text', required: true, maxLength: 100 }
const notes: Field = { name: 'notes', label: 'Notes (optional)', kind: 'notes', maxLength: 500 }
const due: Field = { name: 'dueDate', label: 'Due date (optional)', kind: 'date' }

function accountField(accounts: Account[]): Field {
  return { name: 'accountId', label: 'Account', kind: 'select', required: true, options: accounts.filter((a) => !a.isArchived).map((a) => ({ value: a.id, label: a.name })) }
}
function defaultAccount(accounts: Account[], preferred?: string) {
  const active = accounts.filter((a) => !a.isArchived)
  if (preferred && active.some((a) => a.id === preferred)) return preferred
  return active.length === 1 ? active[0]!.id : ''
}
function cashPreview(amountText: string | undefined, accountName: string | undefined, incoming: boolean) {
  const amount = parseAmount(amountText ?? '')
  if (!amount || !accountName) return null
  return `${formatPkr(amount)} will ${incoming ? 'enter' : 'leave'} ${accountName}. It will not count as ordinary income or expense.`
}

export function DebtFormDialog({ debt, accounts, onClose }: { debt?: Debt; accounts: Account[]; onClose: () => void }) {
  const client = useQueryClient()
  const navigate = useNavigate()
  return <FinanceFormDialog
    title={debt ? 'Edit debt details' : 'Record debt'}
    description={debt ? 'Edit the person, due date or notes. The original amount, account, date and repayment history cannot be changed.'
      : 'Record money you actually lent or borrowed. This creates a linked movement in the selected account.'}
    submitLabel={debt ? 'Save changes' : 'Record debt'}
    fields={debt ? [person, { ...due, minDate: debt.transactionDate }, notes] : [
      { name: 'direction', label: 'Direction', kind: 'select', required: true, options: [{ value: 'Lent', label: 'I lent money' }, { value: 'Borrowed', label: 'I borrowed money' }] },
      person, { name: 'originalAmount', label: 'Original amount (PKR)', kind: 'amount' },
      accountField(accounts),
      { name: 'transactionDate', label: 'Transaction date', kind: 'date', required: true, maxDate: pakistanToday() },
      due, notes,
    ]}
    initial={{ personName: debt?.personName ?? '', direction: debt?.direction ?? 'Lent', originalAmount: debt?.originalAmount.toFixed(2) ?? '',
      accountId: defaultAccount(accounts), transactionDate: debt?.transactionDate ?? pakistanToday(), dueDate: debt?.dueDate ?? '', notes: debt?.notes ?? '' }}
    validate={(v): Values => v.dueDate && v.transactionDate && v.dueDate < v.transactionDate ? { dueDate: 'Due date cannot be before the transaction date.' } : {}}
    preview={debt ? undefined : (v) => cashPreview(v.originalAmount, accounts.find((a) => a.id === v.accountId)?.name, v.direction === 'Borrowed')}
    idempotent={!debt} versioned={Boolean(debt)}
    submit={async (v, requestId) => {
      const details = { personName: v.personName!, dueDate: optional(v.dueDate), notes: optional(v.notes) }
      const result = debt ? await debtsApi.update(debt, details) : await debtsApi.create({
        ...details, requestId, direction: v.direction as DebtDirection, originalAmount: Number(v.originalAmount),
        transactionDate: v.transactionDate!, accountId: v.accountId!,
      })
      client.setQueryData(debtKeys.detail(result.id), result)
      if (!debt) navigate(`/debts/${result.id}`)
    }}
    refresh={() => refreshDebts(client, !debt)}
    successMessage={debt ? 'Debt details updated' : 'Debt and account movement recorded'}
    onClose={onClose}
  />
}

export function RepaymentDialog({ debt, accounts, onClose }: { debt: Debt; accounts: Account[]; onClose: () => void }) {
  const client = useQueryClient()
  const incoming = debt.direction === 'Lent'
  return <FinanceFormDialog
    title="Record repayment"
    description={`${formatPkr(debt.outstandingAmount)} outstanding. ${incoming ? 'Record money returned to you.' : 'Record money you paid back.'} A full repayment settles the debt.`}
    submitLabel="Record repayment"
    fields={[
      { name: 'amount', label: 'Amount (PKR)', kind: 'amount', maxAmount: debt.outstandingAmount },
      accountField(accounts),
      { name: 'repaymentDate', label: 'Repayment date', kind: 'date', required: true, minDate: debt.transactionDate, maxDate: pakistanToday() },
      notes,
    ]}
    initial={{ amount: '', accountId: defaultAccount(accounts, debt.accountId), repaymentDate: pakistanToday(), notes: '' }}
    preview={(v) => cashPreview(v.amount, accounts.find((a) => a.id === v.accountId)?.name, incoming)}
    idempotent versioned
    submit={async (v, requestId) => {
      const result = await debtsApi.repay(debt, { requestId, amount: Number(v.amount), accountId: v.accountId!, repaymentDate: v.repaymentDate!, notes: optional(v.notes) })
      client.setQueryData(debtKeys.detail(debt.id), result.debt)
    }}
    refresh={() => refreshDebts(client, true)}
    successMessage="Repayment and account movement recorded"
    onClose={onClose}
  />
}
