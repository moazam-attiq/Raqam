import type { UseQueryResult } from '@tanstack/react-query'
import { ArrowDown, ArrowUp, Minus } from 'lucide-react'
import { Card, CardBody } from '@/components/ui/Card'
import { ErrorState } from '@/components/ui/ErrorState'
import { Skeleton } from '@/components/ui/Spinner'
import { cn } from '@/lib/cn'
import { formatDate } from '@/lib/dates'
import { formatPkr } from '@/lib/money'
import { changeBetween } from './dashboard-display'
import type { DashboardSummary } from './dashboard-api'

const icons = { up: ArrowUp, down: ArrowDown, flat: Minus } as const

interface SummaryCardsProps {
  summary: UseQueryResult<DashboardSummary>
}

/** Income, expenses and what is left over for the period, each against the period just before it. */
export function SummaryCards({ summary }: SummaryCardsProps) {
  if (summary.isPending) {
    return (
      <div role="status" aria-label="Loading the period's totals" className="grid gap-4 sm:grid-cols-3">
        <Skeleton className="h-28" />
        <Skeleton className="h-28" />
        <Skeleton className="h-28" />
      </div>
    )
  }
  if (summary.isError) {
    return (
      <Card>
        <ErrorState error={summary.error} onRetry={() => void summary.refetch()} />
      </Card>
    )
  }

  const { current, previous } = summary.data
  const count = current.transactionCount

  return (
    <section aria-label="Totals for the period" aria-busy={summary.isPlaceholderData || undefined}>
      <div className={cn('grid gap-4 sm:grid-cols-3', summary.isPlaceholderData && 'opacity-60')}>
        <Tile label="Income" value={current.income} previous={previous.income} />
        <Tile label="Expenses" value={current.expense} previous={previous.expense} />
        <Tile label="Net" value={current.net} previous={previous.net} signed />
      </div>
      <p className="mt-3 text-sm text-muted">
        {count} {count === 1 ? 'transaction' : 'transactions'} in this period, compared with {formatDate(previous.from)} –{' '}
        {formatDate(previous.to)}. Transfers are not counted.
      </p>
    </section>
  )
}

interface TileProps {
  label: string
  value: number
  previous: number
  /** A negative figure is shown in the expense colour. */
  signed?: boolean
}

function Tile({ label, value, previous, signed = false }: TileProps) {
  const change = changeBetween(value, previous)
  const Icon = icons[change.direction]
  return (
    <Card>
      <CardBody>
        <h2 className="text-sm font-medium text-muted">{label}</h2>
        <p className={cn('num mt-1.5 text-2xl font-semibold tracking-tight', signed && value < 0 ? 'text-expense' : 'text-fg')}>
          {formatPkr(value)}
        </p>
        <p className="mt-1.5 flex items-center gap-1 text-sm text-muted">
          <Icon aria-hidden="true" className="size-4 shrink-0" />
          <span>{change.text}</span>
        </p>
      </CardBody>
    </Card>
  )
}
