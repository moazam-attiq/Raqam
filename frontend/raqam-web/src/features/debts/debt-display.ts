import { sumMoney } from '@/lib/money'
import type { Debt } from './debts-api'

export function debtTotals(debts: Debt[]) {
  const outstanding = debts.filter((debt) => debt.status === 'Outstanding')
  return {
    lent: sumMoney(outstanding.filter((debt) => debt.direction === 'Lent').map((debt) => debt.outstandingAmount)),
    borrowed: sumMoney(outstanding.filter((debt) => debt.direction === 'Borrowed').map((debt) => debt.outstandingAmount)),
    attention: outstanding.filter((debt) => debt.isOverdue || debt.isDueToday).length,
  }
}

export function sortDebts(debts: Debt[]) {
  const priority = (debt: Debt) => debt.status === 'Settled' ? 3 : debt.isOverdue ? 0 : debt.isDueToday ? 1 : 2
  return [...debts].sort((a, b) => priority(a) - priority(b)
    || (a.dueDate ?? '9999-12-31').localeCompare(b.dueDate ?? '9999-12-31')
    || b.transactionDate.localeCompare(a.transactionDate)
    || a.personName.localeCompare(b.personName))
}

export const debtDirectionLabel = (debt: Debt) => debt.direction === 'Lent' ? 'Money lent' : 'Money borrowed'
