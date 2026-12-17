import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Card, CardBody, CardHeader } from '@/components/ui/Card'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { Skeleton } from '@/components/ui/Spinner'
import { Table, Td, Th } from '@/components/ui/Table'
import { cn } from '@/lib/cn'
import { formatPkr } from '@/lib/money'
import { axisTicks, compactAmount, monthName, shortMonthName } from './dashboard-display'
import { useMonthlyTotals } from './dashboard-api'
import type { MonthlyTotals } from './dashboard-api'

export const CHART_MONTHS = 6

interface MonthlyChartCardProps {
  /** Today in API format: the chart ends with the month the person is in (D054). */
  today: string
}

/** Income beside expenses for each of the last months, as columns, with the same figures available as a table. */
export function MonthlyChartCard({ today }: MonthlyChartCardProps) {
  const monthly = useMonthlyTotals(CHART_MONTHS, today)
  const [asTable, setAsTable] = useState(false)
  const rows = monthly.data ?? []
  const hasData = rows.some((row) => row.income > 0 || row.expense > 0)

  return (
    <Card>
      <CardHeader>
        <h2 className="text-sm font-semibold text-fg">Income and expenses, last {CHART_MONTHS} months</h2>
        {hasData && (
          <Button variant="ghost" size="sm" className="shrink-0 whitespace-nowrap" aria-pressed={asTable} onClick={() => setAsTable((value) => !value)}>
            {asTable ? 'Show chart' : 'Show table'}
          </Button>
        )}
      </CardHeader>
      {monthly.isPending ? (
        <CardBody role="status" aria-label="Loading the monthly comparison">
          <Skeleton className="h-64 w-full" />
        </CardBody>
      ) : monthly.isError ? (
        <ErrorState error={monthly.error} onRetry={() => void monthly.refetch()} />
      ) : !hasData ? (
        <EmptyState title="Nothing to compare yet" description={`Income and expenses from the last ${CHART_MONTHS} months will appear here.`} />
      ) : asTable ? (
        <MonthlyTable rows={rows} />
      ) : (
        <MonthlyColumns rows={rows} />
      )}
    </Card>
  )
}

function Legend() {
  return (
    <ul className="mb-4 flex flex-wrap gap-x-5 gap-y-1 text-sm text-fg">
      <li className="flex items-center gap-2">
        <span aria-hidden="true" className="size-3 rounded-[3px] bg-chart-income" />
        Income
      </li>
      <li className="flex items-center gap-2">
        <span aria-hidden="true" className="size-3 rounded-[3px] bg-chart-expense" />
        Expenses
      </li>
    </ul>
  )
}

function MonthlyColumns({ rows }: { rows: MonthlyTotals[] }) {
  const ticks = axisTicks(Math.max(...rows.flatMap((row) => [row.income, row.expense])))
  const top = ticks[ticks.length - 1]!
  const height = (value: number) => (value <= 0 ? 0 : (value / top) * 100)

  return (
    <CardBody>
      <Legend />
      <p className="mb-2 text-xs text-muted">Amounts in rupees (PKR)</p>

      <div className="relative ml-11 h-56 lg:h-72">
        {ticks.map((tick) => (
          <div key={tick} aria-hidden="true" className="absolute inset-x-0 border-t border-line" style={{ bottom: `${height(tick)}%` }}>
            <span className="num absolute right-full top-0 -translate-y-1/2 pr-2 text-xs text-muted">{compactAmount(tick)}</span>
          </div>
        ))}

        <div className="absolute inset-0 flex">
          {rows.map((row, index) => (
            <div
              key={`${row.year}-${row.month}`}
              role="group"
              tabIndex={0}
              aria-label={`${monthName(row)}: income ${formatPkr(row.income)}, expenses ${formatPkr(row.expense)}`}
              className="group relative flex min-w-0 flex-1 items-end justify-center gap-0.5 rounded-md px-1 hover:bg-sunken/70 focus-visible:bg-sunken/70"
            >
              <Bar value={row.income} height={height(row.income)} className="bg-chart-income" />
              <Bar value={row.expense} height={height(row.expense)} className="bg-chart-expense" />
              <div
                aria-hidden="true"
                className={cn(
                  'invisible absolute top-1 z-10 w-44 rounded-lg border border-line bg-surface p-2.5 text-xs shadow-overlay',
                  'group-hover:visible group-focus-visible:visible',
                  index < rows.length / 2 ? 'left-0' : 'right-0',
                )}
              >
                <p className="mb-1.5 font-semibold text-fg">{monthName(row)}</p>
                <TipLine swatch="bg-chart-income" label="Income" value={row.income} />
                <TipLine swatch="bg-chart-expense" label="Expenses" value={row.expense} />
                <p className="num mt-1.5 flex justify-between border-t border-line pt-1.5 text-muted">
                  <span>Net</span>
                  <span className="text-fg">{formatPkr(row.net)}</span>
                </p>
              </div>
            </div>
          ))}
        </div>
      </div>

      <div aria-hidden="true" className="ml-11 flex">
        {rows.map((row, index) => (
          <span key={`${row.year}-${row.month}`} className="min-w-0 flex-1 pt-2 text-center text-xs text-muted">
            {shortMonthName(row)}
            {(index === 0 || row.month === 1) && <span className="block">{row.year}</span>}
          </span>
        ))}
      </div>
    </CardBody>
  )
}

/** One column. Rounded where it ends, flat on the baseline; a tiny non-zero amount still shows. */
function Bar({ value, height, className }: { value: number; height: number; className: string }) {
  return (
    <div
      className={cn('w-3 rounded-t sm:w-5', className)}
      style={{ height: `${height}%`, minHeight: value > 0 ? 2 : 0 }}
    />
  )
}

function TipLine({ swatch, label, value }: { swatch: string; label: string; value: number }) {
  return (
    <p className="num flex items-center justify-between gap-2 py-0.5 text-muted">
      <span className="flex items-center gap-1.5">
        <span className={cn('size-2.5 rounded-[2px]', swatch)} />
        {label}
      </span>
      <span className="text-fg">{formatPkr(value)}</span>
    </p>
  )
}

function MonthlyTable({ rows }: { rows: MonthlyTotals[] }) {
  return (
    <Table>
      <caption className="sr-only">Income, expenses and net for each of the last {CHART_MONTHS} months</caption>
      <thead>
        <tr>
          <Th>Month</Th>
          <Th className="text-right">Income</Th>
          <Th className="text-right">Expenses</Th>
          <Th className="text-right">Net</Th>
        </tr>
      </thead>
      <tbody>
        {rows.map((row) => (
          <tr key={`${row.year}-${row.month}`}>
            <Td>{monthName(row)}</Td>
            <Td className="num text-right">{formatPkr(row.income)}</Td>
            <Td className="num text-right">{formatPkr(row.expense)}</Td>
            <Td className={cn('num text-right', row.net < 0 && 'text-expense')}>{formatPkr(row.net)}</Td>
          </tr>
        ))}
      </tbody>
    </Table>
  )
}
