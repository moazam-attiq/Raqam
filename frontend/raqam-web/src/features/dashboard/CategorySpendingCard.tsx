import type { UseQueryResult } from '@tanstack/react-query'
import { Card, CardBody, CardHeader } from '@/components/ui/Card'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { Skeleton } from '@/components/ui/Spinner'
import { cn } from '@/lib/cn'
import { formatPkr } from '@/lib/money'
import { categoryRows, sharePercent } from './dashboard-display'
import type { DashboardSummary } from './dashboard-api'

interface CategorySpendingCardProps {
  summary: UseQueryResult<DashboardSummary>
}

/**
 * Where the period's spending went: one bar per top-level category, largest first, all one colour
 * because the bars are ranked by size, not told apart by identity. Every figure is also printed,
 * so nothing depends on the bar.
 */
export function CategorySpendingCard({ summary }: CategorySpendingCardProps) {
  const rows = summary.data ? categoryRows(summary.data.expenseByCategory) : []

  return (
    <Card>
      <CardHeader>
        <h2 className="text-sm font-semibold text-fg">Spending by category</h2>
      </CardHeader>
      {summary.isPending ? (
        <CardBody role="status" aria-label="Loading spending by category" className="space-y-4">
          <Skeleton className="h-8 w-full" />
          <Skeleton className="h-8 w-full" />
          <Skeleton className="h-8 w-2/3" />
        </CardBody>
      ) : summary.isError ? (
        // The totals above already offer a retry for the same request.
        <ErrorState error={summary.error} />
      ) : rows.length === 0 ? (
        <EmptyState title="No spending in this period" description="Expenses you record will be ranked here by category." />
      ) : (
        <ul className={cn('space-y-4 p-5', summary.isPlaceholderData && 'opacity-60')}>
          {rows.map((row) => (
            <li key={row.key}>
              <div className="flex items-baseline justify-between gap-3 text-sm">
                <span className="min-w-0 truncate font-medium text-fg">{row.name}</span>
                <span className="num shrink-0 text-muted">
                  <span className="font-medium text-fg">{formatPkr(row.amount)}</span> · {sharePercent(row.percent)}
                </span>
              </div>
              <div aria-hidden="true" className="mt-1.5 h-2.5 rounded-full bg-sunken">
                <div className="h-full min-w-1 rounded-full bg-brand" style={{ width: `${row.width}%` }} />
              </div>
            </li>
          ))}
        </ul>
      )}
    </Card>
  )
}
