import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { json, mockApi } from '@/test/api-mock'
import type { Call } from '@/test/api-mock'
import { renderApp } from '@/test/render-app'
import { formatPkr } from '@/lib/money'
import type { Budget } from '@/features/budgets/budgets-api'
import type { DashboardSummary, MonthlyTotals, PeriodTotals } from './dashboard-api'

/** Text matchers collapse the non-breaking space the currency format uses, so the expected text must be collapsed too. */
const money = (value: number) => formatPkr(value).replace(/\s/g, ' ')

const user = { id: '1', email: 'me@example.com' }

const totals = (overrides: Partial<PeriodTotals>): PeriodTotals => ({
  from: '2026-11-01', to: '2026-11-30', income: 0, expense: 0, net: 0, transactionCount: 0, ...overrides,
})

const summary: DashboardSummary = {
  current: totals({ income: 60000, expense: 24000, net: 36000, transactionCount: 14 }),
  previous: totals({ from: '2026-10-02', to: '2026-10-31', income: 50000, expense: 30000, net: 20000 }),
  expenseByCategory: [
    { categoryId: 'food', name: 'Food', amount: 12000, percentOfExpense: 50 },
    { categoryId: 'fuel', name: 'Fuel', amount: 8000, percentOfExpense: 33.33 },
    { categoryId: 'fun', name: 'Fun', amount: 4000, percentOfExpense: 16.66 },
  ],
}

const month = (m: number, income: number, expense: number, year = 2026): MonthlyTotals => ({
  year, month: m, income, expense, net: income - expense,
})
const monthly: MonthlyTotals[] = [
  month(6, 40000, 30000), month(7, 45000, 52000), month(8, 0, 0), month(9, 48000, 20000), month(10, 50000, 30000), month(11, 60000, 24000),
]

const budget = (overrides: Partial<Budget>): Budget => ({
  id: 'b1', year: 2026, month: 11, categoryId: null, amount: 40000, spent: 10000, remaining: 30000, percentUsed: 25,
  status: 'OnTrack', createdAtUtc: '', updatedAtUtc: '', version: 1, ...overrides,
})

interface Setup {
  summary?: DashboardSummary
  monthly?: MonthlyTotals[]
  budgets?: Budget[]
}

function fakeApi({ summary: summaryBody = summary, monthly: monthlyBody = monthly, budgets = [] }: Setup = {}, extra: (call: Call) => Response | undefined = () => undefined) {
  return mockApi((call) => {
    const { method, path } = call
    if (method === 'GET' && path === '/auth/me') return json(user)
    const custom = extra(call)
    if (custom) return custom
    if (method === 'GET' && path === '/dashboard/summary') return json(summaryBody)
    if (method === 'GET' && path === '/dashboard/monthly') return json(monthlyBody)
    if (method === 'GET' && path === '/budgets') return json(budgets)
    if (method === 'GET' && path === '/accounts') return json([])
    if (method === 'GET' && path === '/categories') {
      return json([{ id: 'food', name: 'Food', type: 'Expense', parentCategoryId: null, colour: null, icon: null, isArchived: false, createdAtUtc: '', updatedAtUtc: '', version: 1 }])
    }
    if (method === 'GET' && path === '/transactions') return json({ items: [], page: 1, pageSize: 8, totalCount: 0, totalPages: 1 })
    return undefined
  })
}

// Only the clock is faked, so waiting for requests still works. "Today" is 23 Nov 2026.
beforeEach(() => {
  vi.useFakeTimers({ toFake: ['Date'] })
  vi.setSystemTime(new Date(2026, 10, 23, 12, 0, 0))
})

afterEach(() => {
  vi.useRealTimers()
  vi.unstubAllGlobals()
  localStorage.clear()
})

const lastSummaryQuery = (api: ReturnType<typeof fakeApi>) => api.sent('GET', '/dashboard/summary').at(-1)!.query

describe('the period totals', () => {
  it('shows income, expenses and net for this month, each against the previous period', async () => {
    const api = fakeApi()
    renderApp('/dashboard')

    const totalsSection = await screen.findByRole('region', { name: 'Totals for the period' })
    const [income, expenses, net] = ['Income', 'Expenses', 'Net'].map((name) => within(totalsSection).getByRole('heading', { name }).closest('div')!)
    expect(within(income!).getByText(money(60000))).toBeInTheDocument()
    expect(within(income!).getByText('Up 20.0%')).toBeInTheDocument()
    expect(within(expenses!).getByText(money(24000))).toBeInTheDocument()
    expect(within(expenses!).getByText('Down 20.0%')).toBeInTheDocument()
    expect(within(net!).getByText(money(36000))).toBeInTheDocument()
    expect(within(net!).getByText('Up 80.0%')).toBeInTheDocument()

    // The previous period is the one the server chose, spelled out.
    expect(totalsSection).toHaveTextContent('14 transactions in this period, compared with 2 Oct 2026 – 31 Oct 2026. Transfers are not counted.')
    expect(lastSummaryQuery(api)).toEqual({ from: '2026-11-01', to: '2026-11-30' })
    expect(screen.getByText('1 Nov 2026 – 30 Nov 2026')).toBeInTheDocument()
  })

  it('shows a net loss in the expense colour and says when there is nothing to compare with', async () => {
    fakeApi({
      summary: {
        ...summary,
        current: totals({ income: 1000, expense: 3000, net: -2000, transactionCount: 1 }),
        previous: totals({ from: '2026-10-02', to: '2026-10-31' }),
      },
    })
    renderApp('/dashboard')

    const netTile = (await screen.findByRole('heading', { name: 'Net' })).closest('div')!
    expect(within(netTile).getByText(money(-2000))).toHaveClass('text-expense')
    expect(within(netTile).getByText(`Down from ${money(0)}`)).toBeInTheDocument()
    expect(screen.getByText(/1 transaction in this period/)).toBeInTheDocument()
  })

  it('shows its own error with a retry, once', async () => {
    fakeApi({}, (call) => (call.path === '/dashboard/summary' ? json({ title: 'Boom' }, 500) : undefined))
    renderApp('/dashboard')

    expect(await screen.findByRole('button', { name: /Try again/ })).toBeInTheDocument()
    // The other sections still load, and one retry is offered for the one failed request.
    expect(await screen.findByRole('button', { name: 'Show table' })).toBeInTheDocument()
    expect(screen.getAllByRole('button', { name: /Try again/ })).toHaveLength(1)
  })
})

describe('choosing the period', () => {
  it('asks for last month and keeps the choice in the address', async () => {
    const api = fakeApi()
    renderApp('/dashboard')
    const u = userEvent.setup()

    await screen.findByRole('region', { name: 'Totals for the period' })
    expect(screen.getByRole('button', { name: 'This month' })).toHaveAttribute('aria-pressed', 'true')

    await u.click(screen.getByRole('button', { name: 'Last month' }))

    await waitFor(() => expect(lastSummaryQuery(api)).toEqual({ from: '2026-10-01', to: '2026-10-31' }))
    expect(screen.getByRole('button', { name: 'Last month' })).toHaveAttribute('aria-pressed', 'true')
    expect(screen.getByRole('button', { name: 'This month' })).toHaveAttribute('aria-pressed', 'false')
    expect(screen.getByText('1 Oct 2026 – 31 Oct 2026')).toBeInTheDocument()
  })

  it('asks for this year', async () => {
    const api = fakeApi()
    renderApp('/dashboard')
    const u = userEvent.setup()

    await u.click(await screen.findByRole('button', { name: 'This year' }))

    await waitFor(() => expect(lastSummaryQuery(api)).toEqual({ from: '2026-01-01', to: '2026-12-31' }))
  })

  it('opens at the period in the address', async () => {
    const api = fakeApi()
    renderApp('/dashboard?period=last-month')

    await screen.findByRole('region', { name: 'Totals for the period' })
    expect(lastSummaryQuery(api)).toEqual({ from: '2026-10-01', to: '2026-10-31' })
    expect(screen.getByRole('button', { name: 'Last month' })).toHaveAttribute('aria-pressed', 'true')
  })

  it('opens at a custom range in the address', async () => {
    const api = fakeApi()
    renderApp('/dashboard?period=custom&from=2026-09-05&to=2026-10-20')

    await screen.findByRole('region', { name: 'Totals for the period' })
    expect(lastSummaryQuery(api)).toEqual({ from: '2026-09-05', to: '2026-10-20' })
    expect(screen.getByLabelText('From')).toHaveValue('5 Sep 2026')
    expect(screen.getByLabelText('To')).toHaveValue('20 Oct 2026')
  })

  it('starts a custom range as the month so far, and only sends ranges that are valid', async () => {
    const api = fakeApi()
    renderApp('/dashboard')
    const u = userEvent.setup()

    await u.click(await screen.findByRole('button', { name: 'Custom range' }))
    await waitFor(() => expect(lastSummaryQuery(api)).toEqual({ from: '2026-11-01', to: '2026-11-23' }))
    const sent = api.sent('GET', '/dashboard/summary').length

    // An end before the start is explained and never sent.
    const to = screen.getByLabelText('To')
    await u.clear(to)
    await u.type(to, '15 Oct 2026')
    await u.tab()
    expect(await screen.findByText('The start date must be on or before the end date.')).toBeInTheDocument()
    expect(api.sent('GET', '/dashboard/summary')).toHaveLength(sent)

    // Moving the start back makes it valid, and it is sent.
    const from = screen.getByLabelText('From')
    await u.clear(from)
    await u.type(from, '1 Oct 2026')
    await u.tab()
    await waitFor(() => expect(lastSummaryQuery(api)).toEqual({ from: '2026-10-01', to: '2026-10-15' }))
    expect(screen.queryByText('The start date must be on or before the end date.')).not.toBeInTheDocument()
  })

  it('refuses a day after today in a custom range', async () => {
    fakeApi()
    renderApp('/dashboard?period=custom&from=2026-11-01&to=2026-11-23')
    const u = userEvent.setup()

    const to = await screen.findByLabelText('To')
    await u.clear(to)
    await u.type(to, '24 Nov 2026')
    await u.tab()

    expect(await screen.findByText('Choose 23 Nov 2026 or earlier.')).toBeInTheDocument()
  })
})

describe('spending by category', () => {
  it('ranks the categories with their amounts and shares', async () => {
    fakeApi()
    renderApp('/dashboard')

    const card = (await screen.findByRole('heading', { name: 'Spending by category' })).closest('div')!.parentElement!
    const rows = await within(card).findAllByRole('listitem')
    expect(rows.map((row) => row.textContent)).toEqual([
      `Food${formatPkr(12000)} · 50%`,
      `Fuel${formatPkr(8000)} · 33%`,
      `Fun${formatPkr(4000)} · 16%`,
    ])
  })

  it('says so when nothing was spent', async () => {
    fakeApi({ summary: { ...summary, expenseByCategory: [] } })
    renderApp('/dashboard')

    expect(await screen.findByText('No spending in this period')).toBeInTheDocument()
  })
})

describe('income and expenses by month', () => {
  it('asks for the last 6 months ending today, and gives each month a readable label', async () => {
    const api = fakeApi()
    renderApp('/dashboard')

    const nov = await screen.findByRole('group', { name: `Nov 2026: income ${formatPkr(60000)}, expenses ${formatPkr(24000)}` })
    expect(nov).toHaveAttribute('tabindex', '0')
    expect(screen.getAllByRole('group').filter((group) => group.getAttribute('aria-label')?.includes(': income'))).toHaveLength(6)
    expect(api.sent('GET', '/dashboard/monthly')[0]!.query).toEqual({ months: '6', to: '2026-11-23' })
    // A month with nothing is a zero, not a gap.
    expect(screen.getByRole('group', { name: `Aug 2026: income ${formatPkr(0)}, expenses ${formatPkr(0)}` })).toBeInTheDocument()
    // A legend names both series, so colour is never the only way to tell them apart.
    const chart = screen.getByRole('heading', { name: 'Income and expenses, last 6 months' }).closest('div')!.parentElement!
    expect(within(chart).getAllByRole('listitem').map((item) => item.textContent)).toEqual(['Income', 'Expenses'])
  })

  it('has a table of the same figures', async () => {
    fakeApi()
    renderApp('/dashboard')
    const u = userEvent.setup()

    await u.click(await screen.findByRole('button', { name: 'Show table' }))

    const table = await screen.findByRole('table', { name: /Income, expenses and net for each of the last 6 months/ })
    const jul = within(table).getByRole('row', { name: /Jul 2026/ })
    expect(within(jul).getAllByRole('cell').map((cell) => cell.textContent)).toEqual([
      'Jul 2026', formatPkr(45000), formatPkr(52000), formatPkr(-7000),
    ])
    expect(screen.getByRole('button', { name: 'Show chart' })).toBeInTheDocument()

    await u.click(screen.getByRole('button', { name: 'Show chart' }))
    expect(screen.queryByRole('table')).not.toBeInTheDocument()
  })

  it('says so when there is nothing in any month', async () => {
    fakeApi({ monthly: monthly.map((row) => month(row.month, 0, 0)) })
    renderApp('/dashboard')

    expect(await screen.findByText('Nothing to compare yet')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Show table' })).not.toBeInTheDocument()
  })

  it('shows its own error with a retry', async () => {
    fakeApi({}, (call) => (call.path === '/dashboard/monthly' ? json({ title: 'Boom' }, 500) : undefined))
    renderApp('/dashboard')

    expect(await screen.findByRole('button', { name: /Try again/ })).toBeInTheDocument()
    // The totals and the categories are unaffected.
    expect(await screen.findByText(money(60000))).toBeInTheDocument()
  })
})

describe('budgets on the dashboard', () => {
  const food = budget({ id: 'b2', categoryId: 'food', amount: 10000, spent: 8500, remaining: 1500, percentUsed: 85, status: 'NearLimit' })
  const overall = budget({ id: 'b1', amount: 40000, spent: 10000, remaining: 30000, percentUsed: 25, status: 'OnTrack' })

  it('asks for the current month, lists the most-used budget first and raises the alert', async () => {
    const api = fakeApi({ budgets: [overall, food] })
    renderApp('/dashboard?period=last-month')

    const card = (await screen.findByRole('heading', { name: 'Budgets for November 2026' })).closest('div')!.parentElement!
    // The month is today's, even while the figures above show last month.
    expect(api.sent('GET', '/budgets')[0]!.query).toEqual({ year: '2026', month: '11' })
    const meters = await within(card).findAllByRole('progressbar')
    expect(meters.map((meter) => meter.getAttribute('aria-label'))).toEqual(['Food budget used', 'Overall budget budget used'])
    expect(meters[0]).toHaveAttribute('aria-valuetext', '85% used')
    expect(within(card).getByRole('region', { name: 'Budget alerts' })).toHaveTextContent('Food has used 85% of its budget.')
    expect(within(card).getByText('Near limit')).toBeInTheDocument()
    expect(within(card).getByRole('link', { name: /Manage budgets/ })).toHaveAttribute('href', '/budgets')
  })

  it('has no alert when every budget is on track', async () => {
    fakeApi({ budgets: [overall] })
    renderApp('/dashboard')

    expect(await screen.findByRole('progressbar', { name: 'Overall budget budget used' })).toBeInTheDocument()
    expect(screen.queryByRole('region', { name: 'Budget alerts' })).not.toBeInTheDocument()
  })

  it('shows the first five and links to the rest', async () => {
    const many = Array.from({ length: 7 }, (_, index) => budget({ id: `m${index}`, categoryId: 'food', percentUsed: index }))
    fakeApi({ budgets: many })
    renderApp('/dashboard')

    expect(await screen.findAllByRole('progressbar')).toHaveLength(5)
    expect(screen.getByRole('link', { name: /All 7 budgets/ })).toHaveAttribute('href', '/budgets')
  })

  it('invites a first budget when there is none', async () => {
    fakeApi({ budgets: [] })
    renderApp('/dashboard')

    expect(await screen.findByText('No budgets this month')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Set a budget' })).toHaveAttribute('href', '/budgets')
  })

  it('shows its own error with a retry', async () => {
    fakeApi({}, (call) => (call.path === '/budgets' ? json({ title: 'Boom' }, 500) : undefined))
    renderApp('/dashboard')

    expect(await screen.findByRole('button', { name: /Try again/ })).toBeInTheDocument()
  })
})
