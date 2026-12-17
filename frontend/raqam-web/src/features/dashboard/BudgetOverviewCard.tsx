import { ArrowRight, TriangleAlert } from 'lucide-react'
import { Link } from 'react-router'
import { Badge } from '@/components/ui/Badge'
import { Card, CardBody, CardHeader } from '@/components/ui/Card'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { Skeleton } from '@/components/ui/Spinner'
import { cn } from '@/lib/cn'
import { formatPkr } from '@/lib/money'
import { alertText, barFill, percentText, remainingText, statusLabels, statusTone } from '@/features/budgets/budget-display'
import { currentMonth, monthLabel } from '@/features/budgets/budget-month'
import { useBudgets } from '@/features/budgets/budgets-api'
import type { Budget } from '@/features/budgets/budgets-api'
import { useCategories } from '@/features/categories/categories-api'
import { categoryOptions } from '@/features/categories/category-options'

const MAX_ROWS = 5

/** The most-used budgets first, so what needs attention is at the top. Equal use keeps the server's order. */
function mostUsedFirst(budgets: Budget[]): Budget[] {
  return [...budgets].sort((a, b) => b.percentUsed - a.percentUsed)
}

/**
 * This month's budgets and any alerts (80% and 100%, D053). Always the month the person is in, whatever
 * period the figures above show: a budget is a monthly limit.
 */
export function BudgetOverviewCard() {
  const month = currentMonth()
  const budgets = useBudgets(month.year, month.month)
  const categories = useCategories(true)

  const labels = new Map(categoryOptions(categories.data ?? [], { type: 'Expense', includeArchived: true }).map((option) => [option.id, option.label]))
  const labelOf = (budget: Budget) => (budget.categoryId === null ? 'Overall budget' : (labels.get(budget.categoryId) ?? 'Unknown category'))

  const list = mostUsedFirst(budgets.data ?? [])
  const shown = list.slice(0, MAX_ROWS)
  const alerts = list.flatMap((budget) => {
    const text = alertText(labelOf(budget), budget)
    return text ? [{ id: budget.id, text, status: budget.status }] : []
  })

  return (
    <Card>
      <CardHeader>
        <h2 className="text-sm font-semibold text-fg">Budgets for {monthLabel(month)}</h2>
        <Link to="/budgets" className="inline-flex items-center gap-1 text-sm font-medium text-brand underline-offset-4 hover:underline">
          {list.length > MAX_ROWS ? `All ${list.length} budgets` : 'Manage budgets'}
          <ArrowRight className="size-4" aria-hidden="true" />
        </Link>
      </CardHeader>

      {budgets.isPending ? (
        <CardBody role="status" aria-label="Loading budgets" className="space-y-4">
          <Skeleton className="h-10 w-full" />
          <Skeleton className="h-10 w-2/3" />
        </CardBody>
      ) : budgets.isError ? (
        <ErrorState error={budgets.error} onRetry={() => void budgets.refetch()} />
      ) : list.length === 0 ? (
        <EmptyState
          title="No budgets this month"
          description="Set a limit and its use will show here, with a warning at 80% and when it is passed."
          action={
            <Link to="/budgets" className="text-sm font-medium text-brand underline-offset-4 hover:underline">
              Set a budget
            </Link>
          }
        />
      ) : (
        <>
          {alerts.length > 0 && (
            <section
              aria-label="Budget alerts"
              className={cn(
                'm-5 mb-0 flex gap-3 rounded-lg border px-4 py-3 text-sm text-fg',
                alerts.some((alert) => alert.status === 'LimitReached') ? 'border-expense/40 bg-expense-soft' : 'border-warn/40 bg-warn-soft',
              )}
            >
              <TriangleAlert aria-hidden="true" className="mt-0.5 size-4 shrink-0" />
              <ul className="space-y-1">
                {alerts.map((alert) => (
                  <li key={alert.id}>{alert.text}</li>
                ))}
              </ul>
            </section>
          )}
          <ul className="space-y-5 p-5">
            {shown.map((budget) => (
              <BudgetMeter key={budget.id} budget={budget} label={labelOf(budget)} />
            ))}
          </ul>
        </>
      )}
    </Card>
  )
}

function BudgetMeter({ budget, label }: { budget: Budget; label: string }) {
  const width = Math.min(100, Math.max(0, budget.percentUsed))
  return (
    <li>
      <div className="flex items-center gap-3">
        <h3 className="min-w-0 flex-1 truncate text-sm font-medium text-fg">{label}</h3>
        <Badge tone={statusTone[budget.status]}>{statusLabels[budget.status]}</Badge>
      </div>
      <div
        role="progressbar"
        aria-label={`${label} budget used`}
        aria-valuemin={0}
        aria-valuemax={100}
        aria-valuenow={Math.floor(width)}
        aria-valuetext={`${percentText(budget)} used`}
        className="mt-2 h-2 overflow-hidden rounded-full bg-sunken"
      >
        <div className={cn('h-full rounded-full', barFill[budget.status])} style={{ width: `${width}%` }} />
      </div>
      <div className="mt-1.5 flex flex-wrap items-baseline justify-between gap-x-4 text-sm">
        <p className="num text-muted">
          <span className="font-medium text-fg">{formatPkr(budget.spent)}</span> of {formatPkr(budget.amount)} · {percentText(budget)}
        </p>
        <p className={cn('num', budget.remaining < 0 ? 'font-medium text-expense' : 'text-muted')}>{remainingText(budget)}</p>
      </div>
    </li>
  )
}
