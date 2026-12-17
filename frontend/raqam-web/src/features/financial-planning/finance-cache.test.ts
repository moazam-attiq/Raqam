import { QueryClient } from '@tanstack/react-query'
import { describe, expect, it } from 'vitest'
import { accountKeys } from '@/features/accounts/accounts-api'
import { budgetKeys } from '@/features/budgets/budgets-api'
import { dashboardKeys } from '@/features/dashboard/dashboard-api'
import { debtKeys } from '@/features/debts/debts-api'
import { recurringKeys } from '@/features/recurring-transactions/recurring-keys'
import { savingsKeys } from '@/features/savings-goals/savings-api'
import { transactionKeys } from '@/features/transactions/transactions-api'
import { refreshDebts, refreshSavings } from './finance-cache'

const keys = [
  savingsKeys.list(false), savingsKeys.list(true), savingsKeys.detail('goal'), savingsKeys.history('goal'),
  debtKeys.list, debtKeys.detail('debt'), debtKeys.history('debt'),
  accountKeys.balance('cash'), transactionKeys.all, dashboardKeys.all, budgetKeys.all, recurringKeys.all,
]
function clientWithRecords() {
  const client = new QueryClient()
  for (const key of keys) client.setQueryData(key, { example: true })
  return client
}
describe('planning query invalidation', () => {
  it('virtual goal writes never invalidate the money ledger', async () => {
    const client = clientWithRecords()
    await refreshSavings(client)
    for (const key of keys) expect(client.getQueryState(key)?.isInvalidated).toBe(key[0] === 'savings-goals')
    client.clear()
  })
  it('metadata edits refresh debts only', async () => {
    const client = clientWithRecords()
    await refreshDebts(client, false)
    for (const key of keys) expect(client.getQueryState(key)?.isInvalidated).toBe(key[0] === 'debts')
    client.clear()
  })
  it('cash movements invalidate debts, account balances, ledger and dependent summaries', async () => {
    const client = clientWithRecords()
    await refreshDebts(client, true)
    for (const key of keys) expect(client.getQueryState(key)?.isInvalidated).toBe(key[0] !== 'savings-goals')
    client.clear()
  })
})
