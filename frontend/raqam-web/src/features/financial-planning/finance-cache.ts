import { refreshNotificationsAfterChange } from '@/features/notifications/notifications-api'
import { reportKeys } from '@/features/reports/report-keys'
import type { QueryClient } from '@tanstack/react-query'
import { accountKeys } from '@/features/accounts/accounts-api'
import { transactionKeys } from '@/features/transactions/transactions-api'
import { dashboardKeys } from '@/features/dashboard/dashboard-api'
import { budgetKeys } from '@/features/budgets/budgets-api'
import { recurringKeys } from '@/features/recurring-transactions/recurring-keys'
import { debtKeys } from '@/features/debts/debts-api'
import { savingsKeys } from '@/features/savings-goals/savings-api'

export function refreshSavings(client: QueryClient) {
  void refreshNotificationsAfterChange(client)
  return client.invalidateQueries({ queryKey: savingsKeys.all })
}

export function refreshDebts(client: QueryClient, moneyMoved: boolean) {
  void refreshNotificationsAfterChange(client)
  const keys = [debtKeys.all, ...(moneyMoved ? [accountKeys.all, transactionKeys.all, dashboardKeys.all, reportKeys.all, budgetKeys.all, recurringKeys.all] : [])]
  return Promise.all(keys.map((queryKey) => client.invalidateQueries({ queryKey })))
}
