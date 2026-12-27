import { Route, Routes } from 'react-router'
import { AppShell } from '@/components/layout/AppShell'
import { NotFoundPage } from '@/components/layout/NotFoundPage'
import { AccountDetailPage } from '@/features/accounts/AccountDetailPage'
import { AccountsPage } from '@/features/accounts/AccountsPage'
import { BudgetsPage } from '@/features/budgets/BudgetsPage'
import { CategoriesPage } from '@/features/categories/CategoriesPage'
import { DashboardPage } from '@/features/dashboard/DashboardPage'
import { RequireAuth } from '@/features/auth/RequireAuth'
import { SignInPage } from '@/features/auth/SignInPage'
import { ImportsPage } from '@/features/imports/ImportsPage'
import { ImportDetailPage } from '@/features/imports/ImportDetailPage'
import { RecurringTransactionsPage } from '@/features/recurring-transactions/RecurringTransactionsPage'
import { SavingsGoalsPage } from '@/features/savings-goals/SavingsGoalsPage'
import { SavingsGoalDetailPage } from '@/features/savings-goals/SavingsGoalDetailPage'
import { DebtsPage } from '@/features/debts/DebtsPage'
import { DebtDetailPage } from '@/features/debts/DebtDetailPage'
import { SecurityPage } from '@/features/security/SecurityPage'
import { ReportsPage } from '@/features/reports/ReportsPage'
import { NotificationsPage } from '@/features/notifications/NotificationsPage'
import { NotificationPreferencesPage } from '@/features/notifications/NotificationPreferencesPage'
import { TransactionsPage } from '@/features/transactions/TransactionsPage'

export default function App() {
  return (
    <Routes>
      <Route path="sign-in" element={<SignInPage />} />
      <Route element={<RequireAuth />}>
        <Route element={<AppShell />}>
          <Route index element={<DashboardPage />} />
          <Route path="accounts" element={<AccountsPage />} />
          <Route path="accounts/:id" element={<AccountDetailPage />} />
          <Route path="budgets" element={<BudgetsPage />} />
          <Route path="categories" element={<CategoriesPage />} />
          <Route path="transactions" element={<TransactionsPage />} />
          <Route path="recurring-transactions" element={<RecurringTransactionsPage />} />
          <Route path="imports" element={<ImportsPage />} />
          <Route path="imports/:id" element={<ImportDetailPage />} />
          <Route path="savings-goals" element={<SavingsGoalsPage />} />
          <Route path="savings-goals/:id" element={<SavingsGoalDetailPage />} />
          <Route path="debts" element={<DebtsPage />} />
          <Route path="debts/:id" element={<DebtDetailPage />} />
          <Route path="reports" element={<ReportsPage />} />
          <Route path="notifications" element={<NotificationsPage />} />
          <Route path="notifications/preferences" element={<NotificationPreferencesPage />} />
          <Route path="security" element={<SecurityPage />} />
          <Route path="*" element={<NotFoundPage />} />
        </Route>
      </Route>
    </Routes>
  )
}
