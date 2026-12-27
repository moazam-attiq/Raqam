import { ChevronLeft, ChevronRight } from 'lucide-react'
import { useState, type ReactNode } from 'react'
import { PageHeader } from '@/components/layout/PageHeader'
import { Badge } from '@/components/ui/Badge'
import { Card, CardBody, CardHeader } from '@/components/ui/Card'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { IconButton } from '@/components/ui/IconButton'
import { Pagination } from '@/components/ui/Pagination'
import { Select } from '@/components/ui/Select'
import { Skeleton } from '@/components/ui/Spinner'
import { Table, Td, Th } from '@/components/ui/Table'
import { useAccounts } from '@/features/accounts/accounts-api'
import { useCategories } from '@/features/categories/categories-api'
import { categoryOptions } from '@/features/categories/category-options'
import { canShift, currentMonth, monthLabel, shiftMonth } from '@/features/budgets/budget-month'
import { percentText, statusLabels, statusTone } from '@/features/budgets/budget-display'
import { PeriodFilter } from '@/features/dashboard/PeriodFilter'
import { presetPeriod, type Period } from '@/features/dashboard/dashboard-period'
import { cn } from '@/lib/cn'
import { formatDate, todayApiDate } from '@/lib/dates'
import { formatPkr, sumMoney } from '@/lib/money'
import { ExportDownloadButton } from './ExportDownloadButton'
import { groupings, reportExport, reportTypes, useReport } from './reports-api'
import type { BreakdownReport, BudgetReportRow, CashFlowReport, ReportGrouping, ReportRequest, ReportType } from './reports-api'

export function ReportsPage() {
  const today = todayApiDate()
  const [type, setType] = useState<ReportType>('cash-flow')
  const [period, setPeriod] = useState<Period>(() => presetPeriod('this-month', today))
  const [rangeReady, setRangeReady] = useState(true)
  const [grouping, setGrouping] = useState<ReportGrouping>('Monthly')
  const [accountId, setAccountId] = useState('')
  const [categoryId, setCategoryId] = useState('')
  const [budgetCategoryId, setBudgetCategoryId] = useState('')
  const [month, setMonth] = useState(currentMonth)
  const accounts = useAccounts(true)
  const categories = useCategories(true)
  const isBudget = type === 'budget-performance'
  const request: ReportRequest = isBudget
    ? { type, ...month, categoryId: budgetCategoryId }
    : { type, from: period.from, to: period.to, grouping, accountId, categoryId }
  const report = useReport(request)
  const options = categoryOptions(categories.data ?? [], { includeArchived: true, type: isBudget ? 'Expense' : undefined })

  return (
    <>
      <PageHeader title="Reports" description="Understand your income, spending and budget performance." actions={
        <ExportDownloadButton request={reportExport(request)} disabled={!report.isSuccess || report.isFetching || (!isBudget && !rangeReady)} />
      } />
      <Card className="mb-5">
        <CardBody className="space-y-4">
          <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
            <Filter id="report-type" label="Report">
              <Select id="report-type" value={type} onChange={(event) => {
                const next = event.target.value as ReportType
                if (next === 'budget-performance' || isBudget) setRangeReady(true)
                setType(next)
              }}>
                {Object.entries(reportTypes).map(([key, label]) => <option key={key} value={key}>{label}</option>)}
              </Select>
            </Filter>
            {!isBudget && (
              <Filter id="report-account" label="Account">
                <Select id="report-account" value={accountId} onChange={(event) => setAccountId(event.target.value)} disabled={!accounts.isSuccess}>
                  <option value="">All accounts</option>
                  {(accounts.data ?? []).map((account) => <option key={account.id} value={account.id}>{account.name}{account.isArchived ? ' (archived)' : ''}</option>)}
                </Select>
              </Filter>
            )}
            <Filter id="report-category" label="Category">
              <Select id="report-category" value={isBudget ? budgetCategoryId : categoryId} onChange={(event) => (isBudget ? setBudgetCategoryId : setCategoryId)(event.target.value)} disabled={!categories.isSuccess}>
                <option value="">All categories</option>
                {options.map((option) => <option key={option.id} value={option.id}>{option.label}</option>)}
              </Select>
            </Filter>
            {type === 'cash-flow' && (
              <Filter id="report-grouping" label="Group by">
                <Select id="report-grouping" value={grouping} onChange={(event) => setGrouping(event.target.value as ReportGrouping)}>
                  {groupings.map((value) => <option key={value} value={value}>{value}</option>)}
                </Select>
              </Filter>
            )}
          </div>
          {accounts.isError && !isBudget && <ErrorState error={accounts.error} onRetry={() => void accounts.refetch()} />}
          {categories.isError && <ErrorState error={categories.error} onRetry={() => void categories.refetch()} />}
          {isBudget ? (
            <div className="inline-flex items-center gap-1 rounded-lg border border-line bg-surface p-0.5">
              <IconButton label="Previous month" icon={<ChevronLeft />} disabled={!canShift(month, -1)} onClick={() => setMonth(shiftMonth(month, -1))} />
              <span aria-live="polite" className="min-w-40 px-2 text-center text-sm font-semibold text-fg">{monthLabel(month)}</span>
              <IconButton label="Next month" icon={<ChevronRight />} disabled={!canShift(month, 1)} onClick={() => setMonth(shiftMonth(month, 1))} />
            </div>
          ) : <PeriodFilter period={period} today={today} onChange={setPeriod} onRangeReady={setRangeReady} />}
          {!isBudget && !rangeReady && <p className="text-xs text-muted">Showing the last valid date range. Finish editing both dates to download.</p>}
          {isBudget && <p className="text-xs text-muted">Budgets cover a calendar month across all accounts. Overall and category limits overlap; they are not added together.</p>}
        </CardBody>
      </Card>
      {report.isPending ? (
        <div role="status" aria-label="Loading report" className="space-y-4"><Skeleton className="h-24 w-full" /><Skeleton className="h-64 w-full" /></div>
      ) : report.isError ? (
        <Card><ErrorState error={report.error} onRetry={() => void report.refetch()} /></Card>
      ) : report.data.kind === 'flow' ? (
        <FlowReport key={JSON.stringify(request)} data={report.data.data} type={report.data.type} />
      ) : report.data.kind === 'breakdown' ? (
        <Breakdown data={report.data.data} type={report.data.type} />
      ) : <BudgetReport rows={report.data.data} />}
    </>
  )
}

function Filter({ id, label, children }: { id: string; label: string; children: ReactNode }) {
  return <div className="min-w-0"><label htmlFor={id} className="mb-1 block text-xs font-medium text-muted">{label}</label>{children}</div>
}

function Summary({ income, expense, net, count }: { income: number; expense: number; net: number; count?: number }) {
  const values = [
    { label: 'Income', amount: income, color: 'text-income' },
    { label: 'Expenses', amount: expense, color: 'text-expense' },
    { label: 'Net (income − expenses)', amount: net, color: net < 0 ? 'text-expense' : 'text-income' },
  ]
  return (
    <section aria-label="Report totals" className={cn('grid grid-cols-1 gap-3 sm:grid-cols-2', count === undefined ? 'lg:grid-cols-3' : 'xl:grid-cols-4')}>
      {values.map(({ label, amount, color }) => (
        <Card key={label}><CardBody><p className="text-xs font-medium text-muted">{label}</p><p className={cn('num mt-2 break-all text-xl font-semibold', color)}>{formatPkr(amount)}</p></CardBody></Card>
      ))}
      {count !== undefined && <Card><CardBody><p className="text-xs font-medium text-muted">Income / expense entries</p><p className="num mt-2 text-xl font-semibold text-fg">{count.toLocaleString('en-PK')}</p></CardBody></Card>}
    </section>
  )
}

const movements = [
  ['transfers', 'Transfers'],
  ['debtLent', 'Money lent'],
  ['debtBorrowed', 'Money borrowed'],
  ['repaymentReceived', 'Repayments received'],
  ['repaymentPaid', 'Repayments paid'],
] as const

function periodLabel(from: string, to: string) {
  return from === to ? formatDate(from) : formatDate(from) + ' – ' + formatDate(to)
}

function Amount({ value, tone, max }: { value: number; tone?: 'income' | 'expense' | 'net'; max?: number }) {
  const color = tone === 'income' ? 'text-income' : tone === 'expense' ? 'text-expense' : tone === 'net' ? (value < 0 ? 'text-expense' : 'text-income') : 'text-fg'
  return (
    <Td className={cn('num whitespace-nowrap text-right font-medium', color)}>
      {formatPkr(value)}
      {max !== undefined && <div aria-hidden="true" className="ml-auto mt-1.5 h-1 w-full max-w-32 rounded-full bg-sunken"><div className={cn('h-full rounded-full', tone === 'expense' || (tone === 'net' && value < 0) ? 'bg-chart-expense' : 'bg-chart-income')} style={{ width: (max ? Math.abs(value) / max * 100 : 0) + '%' }} /></div>}
    </Td>
  )
}

function FlowReport({ data, type }: { data: CashFlowReport; type: 'cash-flow' | 'monthly-summary' | 'savings-trend' }) {
  const { totals, periods } = data
  const [page, setPage] = useState(1)
  const pageSize = 30
  const totalPages = Math.max(1, Math.ceil(periods.length / pageSize))
  const currentPage = Math.min(page, totalPages)
  const visible = periods.slice((currentPage - 1) * pageSize, currentPage * pageSize)
  const savings = type === 'savings-trend'
  const max = periods.reduce((highest, row) => Math.max(highest, row.totals.income, row.totals.expense, Math.abs(row.totals.net)), 0)
  return (
    <div className="space-y-5">
      <Summary {...totals} count={totals.incomeExpenseCount} />
      <Card>
        <CardHeader><h2 className="text-sm font-semibold text-fg">{savings ? 'Monthly net savings' : type === 'monthly-summary' ? 'Monthly totals' : 'Income and expenses by period'}</h2></CardHeader>
        {savings && <p className="px-5 pt-3 text-xs text-muted">Net savings means income minus expenses, not savings goal contributions or changes in account balances.</p>}
        {!totals.incomeExpenseCount && <p className="p-5 text-sm text-muted">No income or expenses in this period.</p>}
        <Table>
          <thead><tr><Th>Period</Th><Th className="text-right">Income</Th><Th className="text-right">Expenses</Th><Th className="text-right">{savings ? 'Net savings' : 'Net'}</Th><Th className="text-right">Entries</Th></tr></thead>
          <tbody>
            {visible.map(({ from, to, totals: row }) => (
              <tr key={from}><Td className="num whitespace-nowrap">{periodLabel(from, to)}</Td><Amount value={row.income} tone="income" max={savings ? undefined : max} /><Amount value={row.expense} tone="expense" max={savings ? undefined : max} /><Amount value={row.net} tone="net" max={savings ? max : undefined} /><Td className="num text-right">{row.incomeExpenseCount}</Td></tr>
            ))}
          </tbody>
        </Table>
        <Pagination page={currentPage} pageSize={pageSize} totalCount={periods.length} totalPages={totalPages} onPageChange={setPage} />
      </Card>
      <Card>
        <CardHeader><h2 className="text-sm font-semibold text-fg">Other ledger movement</h2></CardHeader>
        <CardBody>
          <p className="mb-4 text-sm text-muted">Transfers and debt movements are shown separately, not counted as income or expenses. {totals.ledgerEntryCount} total ledger entries.</p>
          <dl className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
            {movements.map(([key, label]) => <div key={key} className="rounded-lg border border-line p-3"><dt className="text-xs text-muted">{label}</dt><dd className="num mt-1 font-semibold text-fg">{formatPkr(totals[key])}</dd></div>)}
          </dl>
        </CardBody>
        <details className="border-t border-line">
          <summary className="cursor-pointer px-5 py-3 text-sm font-medium text-fg">Movement by period{totalPages > 1 ? " (current page)" : ""}</summary>
          <Table>
            <thead><tr><Th>Period</Th>{movements.map(([key, label]) => <Th key={key} className="text-right">{label}</Th>)}<Th className="text-right">Ledger entries</Th></tr></thead>
            <tbody>{visible.map(({ from, to, totals: row }) => <tr key={from}><Td className="num whitespace-nowrap">{periodLabel(from, to)}</Td>{movements.map(([key]) => <Amount key={key} value={row[key]} />)}<Td className="num text-right">{row.ledgerEntryCount}</Td></tr>)}</tbody>
          </Table>
        </details>
      </Card>
    </div>
  )
}

function Breakdown({ data, type }: { data: BreakdownReport; type: 'category-breakdown' | 'account-breakdown' }) {
  const category = type === 'category-breakdown'
  const max = data.rows.reduce((highest, row) => Math.max(highest, row.income, row.expense), 0)
  return (
    <div className="space-y-5">
      <Summary income={data.income} expense={data.expense} net={sumMoney([data.income, -data.expense])} />
      <Card>
        <CardHeader><h2 className="text-sm font-semibold text-fg">{category ? 'Income and expenses by category' : 'Income and expenses by account'}</h2></CardHeader>
        <p className="px-5 py-3 text-xs text-muted">{category ? 'Subcategory amounts are included under their parent category.' : 'Only ordinary income and expenses; transfers and debt movements are excluded.'}</p>
        {!data.rows.length ? <EmptyState title="No matching records" description="Try a different date range or filter." /> : (
          <Table>
            <thead><tr><Th>{category ? 'Category' : 'Account'}</Th><Th className="text-right">Income</Th><Th className="text-right">Expenses</Th><Th className="text-right">Net</Th></tr></thead>
            <tbody>{data.rows.map((row) => <tr key={row.id}><Td>{row.name}</Td><Amount value={row.income} tone="income" max={max} /><Amount value={row.expense} tone="expense" max={max} /><Amount value={row.net} tone="net" /></tr>)}</tbody>
          </Table>
        )}
      </Card>
    </div>
  )
}

function BudgetReport({ rows }: { rows: BudgetReportRow[] }) {
  return (
    <Card>
      <CardHeader><h2 className="text-sm font-semibold text-fg">Budget performance</h2></CardHeader>
      {!rows.length ? <EmptyState title="No matching budgets" description="Choose another month or category." /> : (
        <Table>
          <thead><tr><Th>Budget</Th><Th className="text-right">Limit</Th><Th className="text-right">Spent</Th><Th className="text-right">Remaining</Th><Th className="text-right">Used</Th><Th>Status</Th></tr></thead>
          <tbody>{rows.map((row) => (
            <tr key={row.categoryId ?? 'overall'}>
              <Td>{row.categoryId === null ? 'Overall budget' : row.category}</Td><Amount value={row.budget} /><Amount value={row.spent} tone="expense" /><Amount value={row.remaining} tone="net" />
              <Td className="num text-right">{percentText(row)}</Td><Td><Badge tone={statusTone[row.status]}>{statusLabels[row.status]}</Badge></Td>
            </tr>
          ))}</tbody>
        </Table>
      )}
    </Card>
  )
}
