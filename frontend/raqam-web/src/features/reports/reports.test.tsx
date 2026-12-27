import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { json, mockApi, type Call } from '@/test/api-mock'
import { renderApp } from '@/test/render-app'
import { formatPkr } from '@/lib/money'
import type { CashFlowReport, ReportAmounts } from './reports-api'

const money = (value: number) => formatPkr(value).replace(/\s/g, ' ')
const accountId = '11111111-1111-4111-8111-111111111111'
const categoryId = '22222222-2222-4222-8222-222222222222'
const account = { id: accountId, name: 'Bank', accountType: 'BankAccount', openingBalance: 0, currencyCode: 'PKR', isArchived: true, version: 1 }
const category = { id: categoryId, name: 'Food', type: 'Expense', parentCategoryId: null, isArchived: false, version: 1 }
const amounts: ReportAmounts = {
  income: 60000, expense: 24000, net: 36000, transfers: 100000, debtLent: 8000,
  debtBorrowed: 5000, repaymentReceived: 1000, repaymentPaid: 2000, incomeExpenseCount: 5, ledgerEntryCount: 10,
}
const pdfMime = 'application/pdf'
const pdfFile = () => new Response('%PDF-1.7', { headers: { 'Content-Type': pdfMime } })
const xlsxMime = 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet'
const xlsxFile = () => new Response(new Uint8Array([0x50, 0x4b, 3, 4]), { headers: { 'Content-Type': xlsxMime } })
const file = () => new Response('Date,Income\r\n2026-11-01,60000\r\n', { headers: { 'Content-Type': 'text/csv; charset=utf-8' } })
const empty = { items: [], totalCount: 0, totalPages: 1, page: 1, pageSize: 20 }

function fakeApi(extra: (call: Call) => Response | undefined = () => undefined) {
  return mockApi((call) => {
    const custom = extra(call)
    if (custom) return custom
    if (call.path === '/auth/me') return json({ id: '1', email: 'me@example.com' })
    if (call.path === '/accounts') return json([account])
    if (call.path === '/categories') return json([category])
    if (call.path === '/accounts/' + accountId) return json(account)
    if (call.path === '/accounts/' + accountId + '/balance') return json({ accountId, currencyCode: 'PKR', openingBalance: 0, income: 0, expense: 0, transfersIn: 0, transfersOut: 0, balance: 0 })
    if (call.path === '/transactions' || call.path === '/accounts/' + accountId + '/transactions') return json(empty)
    if (call.path === '/budgets') return json([])
    if (['/reports/cash-flow', '/reports/monthly-summary', '/reports/savings-trend'].includes(call.path)) {
      const from = call.query.from!, to = call.query.to!
      const data: CashFlowReport = { from, to, grouping: 'Monthly', totals: amounts, periods: [{ from, to, totals: amounts }] }
      return json(data)
    }
    if (['/reports/category-breakdown', '/reports/account-breakdown'].includes(call.path)) {
      return json({ from: call.query.from, to: call.query.to, income: 60000, expense: 24000, rows: [{ id: categoryId, name: 'Food', income: 60000, expense: 24000, net: 36000 }] })
    }
    if (call.path === '/reports/budget-performance') return json([
      { categoryId: null, category: 'Overall', budget: 40000, spent: 24000, remaining: 16000, percentUsed: 60, status: 'OnTrack' },
      { categoryId, category: 'Food', budget: 10000, spent: 11000, remaining: -1000, percentUsed: 110, status: 'LimitReached' },
    ])
    if (call.path.startsWith('/exports/')) return call.query.format === 'xlsx' ? xlsxFile() : call.query.format === 'pdf' ? pdfFile() : file()
    return undefined
  })
}

const filenames: string[] = []
const createUrl = vi.fn(() => 'blob:test-csv')
const revokeUrl = vi.fn()
beforeEach(() => {
  vi.useFakeTimers({ toFake: ['Date'] })
  vi.setSystemTime(new Date(2026, 10, 23, 12))
  filenames.length = 0
  createUrl.mockClear()
  revokeUrl.mockClear()
  vi.stubGlobal('URL', class extends URL {
    static createObjectURL = createUrl
    static revokeObjectURL = revokeUrl
  })
  vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (this: HTMLAnchorElement) {
    filenames.push(this.download)
  })
})
afterEach(() => {
  vi.useRealTimers()
  vi.restoreAllMocks()
  vi.unstubAllGlobals()
})

const download = () => screen.getByRole('button', { name: 'Download CSV' })
async function clickDownload() {
  await waitFor(() => expect(download()).toBeEnabled())
  await userEvent.setup().click(download())
}

describe('reports and CSV downloads', () => {
  it('shows ledger movements separately from ordinary net and counts', async () => {
    fakeApi()
    renderApp('/reports')
    const totals = await screen.findByRole('region', { name: 'Report totals' })
    expect(within(totals).getByText(money(36000))).toBeInTheDocument()
    expect(within(totals).getByText('5')).toBeInTheDocument()
    expect(within(totals).queryByText(money(100000))).not.toBeInTheDocument()
    expect(screen.getByText('Transfers and debt movements are shown separately, not counted as income or expenses. 10 total ledger entries.')).toBeInTheDocument()
    expect(screen.getByText('Transfers', { selector: 'dt' })).toBeInTheDocument()
  })

  it('exports the identical selected dates, grouping, archived account and category', async () => {
    const api = fakeApi()
    const user = userEvent.setup()
    renderApp('/reports')
    await screen.findByRole('region', { name: 'Report totals' })
    await user.click(screen.getByRole('button', { name: 'Last month' }))
    await user.selectOptions(screen.getByLabelText('Group by'), 'Weekly')
    await user.selectOptions(screen.getByLabelText('Account'), accountId)
    await user.selectOptions(screen.getByLabelText('Category'), categoryId)
    await clickDownload()
    await waitFor(() => expect(filenames).toEqual(['raqam-cash-flow.csv']))
    const query = { from: '2026-10-01', to: '2026-10-31', grouping: 'Weekly', accountId, categoryId }
    expect(api.sent('GET', '/reports/cash-flow').at(-1)?.query).toEqual(query)
    const exported = api.sent('GET', '/exports/report').at(-1)
    expect(exported?.query).toEqual({ ...query, type: 'cash-flow', format: 'csv' })
    expect(exported?.headers.Accept).toBe('text/csv')
    expect(vi.mocked(fetch).mock.calls.at(-1)?.[1]?.credentials).toBe('include')
  })

  it('uses the monthly endpoint without cash-flow grouping and explains savings', async () => {
    const api = fakeApi()
    const user = userEvent.setup()
    renderApp('/reports')
    await screen.findByRole('region', { name: 'Report totals' })
    await user.selectOptions(screen.getByLabelText('Group by'), 'Daily')
    await user.selectOptions(screen.getByLabelText('Report'), 'monthly-summary')
    await screen.findByRole('heading', { name: 'Monthly totals' })
    expect(api.sent('GET', '/reports/monthly-summary').at(-1)?.query).not.toHaveProperty('grouping')
    await user.selectOptions(screen.getByLabelText('Report'), 'savings-trend')
    expect(await screen.findByRole('heading', { name: 'Monthly net savings' })).toBeInTheDocument()
    expect(screen.getByText(/not savings goal contributions/)).toBeInTheDocument()
  })

  it('switches breakdowns using their endpoints and preserves filter dates', async () => {
    const api = fakeApi()
    const user = userEvent.setup()
    renderApp('/reports')
    await screen.findByRole('region', { name: 'Report totals' })
    await user.selectOptions(screen.getByLabelText('Report'), 'category-breakdown')
    expect(await screen.findByText('Subcategory amounts are included under their parent category.')).toBeInTheDocument()
    expect(within(screen.getByRole('table')).getByText('Food')).toBeInTheDocument()
    await user.selectOptions(screen.getByLabelText('Report'), 'account-breakdown')
    await screen.findByRole('heading', { name: 'Income and expenses by account' })
    expect(api.sent('GET', '/reports/account-breakdown').at(-1)?.query).toEqual({ from: '2026-11-01', to: '2026-11-30' })
  })

  it('uses a separate budget month and category without account or date filters or overlapping totals', async () => {
    const api = fakeApi()
    const user = userEvent.setup()
    renderApp('/reports')
    await screen.findByRole('region', { name: 'Report totals' })
    await user.selectOptions(screen.getByLabelText('Account'), accountId)
    await user.selectOptions(screen.getByLabelText('Report'), 'budget-performance')
    await screen.findByText('Overall budget')
    expect(screen.queryByRole('region', { name: 'Report totals' })).not.toBeInTheDocument()
    expect(screen.queryByLabelText('Account')).not.toBeInTheDocument()
    expect(screen.getByText('Limit reached')).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Previous month' }))
    await user.selectOptions(screen.getByLabelText('Category'), categoryId)
    await clickDownload()
    await waitFor(() => expect(filenames).toEqual(['raqam-budget-performance.csv']))
    const query = { year: '2026', month: '10', categoryId }
    expect(api.sent('GET', '/reports/budget-performance').at(-1)?.query).toEqual(query)
    expect(api.sent('GET', '/exports/report').at(-1)?.query).toEqual({ ...query, type: 'budget-performance', format: 'csv' })
  })

  it('disables export while a custom date is invalid and recovers on a valid date', async () => {
    fakeApi()
    const user = userEvent.setup()
    renderApp('/reports')
    await screen.findByRole('region', { name: 'Report totals' })
    await user.click(screen.getByRole('button', { name: 'Custom range' }))
    const from = screen.getByLabelText('From', { selector: 'input' })
    await user.clear(from)
    await user.type(from, 'not a date')
    await user.tab()
    expect(download()).toBeDisabled()
    expect(screen.getByText(/Showing the last valid date range/)).toBeInTheDocument()
    await user.clear(from)
    await user.type(from, '1 Nov 2026')
    await user.tab()
    await waitFor(() => expect(download()).toBeEnabled())
  })

  it('exports filtered transactions across pages, including account and sort', async () => {
    const api = fakeApi()
    renderApp('/transactions?from=2026-10-01&to=2026-10-31&type=Expense&account=' + accountId + '&category=' + categoryId + '&q=coffee&sort=AmountAsc&page=2')
    await clickDownload()
    await waitFor(() => expect(filenames).toEqual(['raqam-account-history.csv']))
    expect(api.sent('GET', '/exports/transactions').at(-1)?.query).toEqual({
      format: 'csv', from: '2026-10-01', to: '2026-10-31', type: 'Expense', accountId, categoryId, search: 'coffee', sort: 'AmountAsc',
    })
  })

  it('exports all account history even for an archived account', async () => {
    const api = fakeApi()
    renderApp('/accounts/' + accountId)
    await clickDownload()
    await waitFor(() => expect(filenames).toEqual(['raqam-account-history.csv']))
    expect(api.sent('GET', '/exports/transactions').at(-1)?.query).toEqual({ format: 'csv', accountId })
  })

  it('exports the budget page month, not the current month', async () => {
    const api = fakeApi()
    renderApp('/budgets?month=2026-08')
    await clickDownload()
    await waitFor(() => expect(filenames).toEqual(['raqam-budget-performance.csv']))
    expect(api.sent('GET', '/exports/report').at(-1)?.query).toEqual({ format: 'csv', type: 'budget-performance', year: '2026', month: '8' })
  })

  it.each([
    ['/reports', '/exports/report', 'raqam-cash-flow.xlsx', { type: 'cash-flow', from: '2026-11-01', to: '2026-11-30', grouping: 'Monthly' }],
    ['/transactions?from=2026-10-01&to=2026-10-31&type=Expense&q=coffee&page=2', '/exports/transactions', 'raqam-transactions.xlsx', { from: '2026-10-01', to: '2026-10-31', type: 'Expense', search: 'coffee', sort: 'DateDesc' }],
    ['/accounts/' + accountId, '/exports/transactions', 'raqam-account-history.xlsx', { accountId }],
    ['/budgets?month=2026-08', '/exports/report', 'raqam-budget-performance.xlsx', { type: 'budget-performance', year: '2026', month: '8' }],
  ])('downloads Excel with the existing filters at %s', async (path, endpoint, filename, query) => {
    const api = fakeApi()
    const user = userEvent.setup()
    renderApp(path)
    const select = await screen.findByLabelText('Export format')
    await waitFor(() => expect(select).toBeEnabled())
    await user.selectOptions(select, 'xlsx')
    await user.click(screen.getByRole('button', { name: 'Download Excel' }))
    await waitFor(() => expect(filenames).toEqual([filename]))
    expect(api.sent('GET', endpoint).at(-1)?.query).toEqual({ ...query, format: 'xlsx' })
    expect(api.sent('GET', endpoint).at(-1)?.headers.Accept).toBe(xlsxMime)
    expect(createUrl).toHaveBeenCalledTimes(1)
  })

  it.each([
    ['/reports', '/exports/report', 'raqam-cash-flow.pdf', { type: 'cash-flow', from: '2026-11-01', to: '2026-11-30', grouping: 'Monthly' }],
    ['/transactions?from=2026-10-01&to=2026-10-31&type=Expense&q=coffee&page=2', '/exports/transactions', 'raqam-transactions.pdf', { from: '2026-10-01', to: '2026-10-31', type: 'Expense', search: 'coffee', sort: 'DateDesc' }],
    ['/accounts/' + accountId, '/exports/transactions', 'raqam-account-history.pdf', { accountId }],
    ['/budgets?month=2026-08', '/exports/report', 'raqam-budget-performance.pdf', { type: 'budget-performance', year: '2026', month: '8' }],
  ])('downloads PDF with the existing filters at %s', async (path, endpoint, filename, query) => {
    const api = fakeApi()
    const user = userEvent.setup()
    renderApp(path)
    const select = await screen.findByLabelText('Export format')
    await waitFor(() => expect(select).toBeEnabled())
    await user.selectOptions(select, 'pdf')
    await user.click(screen.getByRole('button', { name: 'Download PDF' }))
    await waitFor(() => expect(filenames).toEqual([filename]))
    expect(api.sent('GET', endpoint).at(-1)?.query).toEqual({ ...query, format: 'pdf' })
    expect(api.sent('GET', endpoint).at(-1)?.headers.Accept).toBe(pdfMime)
  })

  it('shows the PDF-specific row limit without saving a file', async () => {
    fakeApi(call => call.path === '/exports/report' ? json({ detail: 'PDF export contains more than 1000 rows. Narrow the filters or choose CSV or Excel.' }, 400) : undefined)
    const user = userEvent.setup()
    renderApp('/reports')
    const select = await screen.findByLabelText('Export format')
    await waitFor(() => expect(select).toBeEnabled())
    await user.selectOptions(select, 'pdf')
    await user.click(screen.getByRole('button', { name: 'Download PDF' }))
    expect(await screen.findByText(/PDF export contains more than 1000 rows/)).toBeInTheDocument()
    expect(createUrl).not.toHaveBeenCalled()
  })

  it('rejects a CSV body returned for an Excel selection', async () => {
    fakeApi(call => call.path === '/exports/report' ? file() : undefined)
    const user = userEvent.setup()
    renderApp('/reports')
    const select = await screen.findByLabelText('Export format')
    await waitFor(() => expect(select).toBeEnabled())
    await user.selectOptions(select, 'xlsx')
    await user.click(screen.getByRole('button', { name: 'Download Excel' }))
    expect(await screen.findByText('The server did not return an Excel file.')).toBeInTheDocument()
    expect(createUrl).not.toHaveBeenCalled()
  })

  it('never creates a file for a rejected export or a non-CSV response', async () => {
    let attempts = 0
    fakeApi(call => call.path === '/exports/report' ? (++attempts === 1 ? json({ detail: 'Narrow the filters and try again.' }, 400) : json({ not: 'csv' })) : undefined)
    renderApp('/reports')
    await clickDownload()
    expect(await screen.findByText('Narrow the filters and try again.')).toBeInTheDocument()
    await clickDownload()
    expect(await screen.findByText('The server did not return a CSV file.')).toBeInTheDocument()
    expect(createUrl).not.toHaveBeenCalled()
    expect(filenames).toEqual([])
  })

  it('treats a CSV 401 as an expired session', async () => {
    fakeApi(call => call.path === '/exports/report' ? json({}, 401) : undefined)
    renderApp('/reports')
    await clickDownload()
    await screen.findByRole('heading', { name: /sign in/i })
    expect(createUrl).not.toHaveBeenCalled()
  })
})
