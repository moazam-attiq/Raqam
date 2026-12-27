import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { json, mockApi, type Call } from '@/test/api-mock'
import { renderApp } from '@/test/render-app'
import type { Account } from '@/features/accounts/accounts-api'
import type { Contribution, GoalInput, SavingsGoal } from '@/features/savings-goals/savings-api'
import type { Debt, DebtInput, Repayment } from '@/features/debts/debts-api'
import { pakistanToday } from '@/features/recurring-transactions/recurring-display'

const account: Account = { id: 'cash', name: 'Cash wallet', accountType: 'Cash', openingBalance: 1000, currencyCode: 'PKR', institutionName: null, isArchived: false, createdAtUtc: '', updatedAtUtc: '', version: 1 }
const otherAccount = { ...account, id: 'bank', name: 'Bank account', accountType: 'BankAccount' as const }
const archivedAccount = { ...account, id: 'old', name: 'Archived wallet', isArchived: true }
const goal = (overrides: Partial<SavingsGoal> = {}): SavingsGoal => ({ id: 'g1', name: 'Emergency fund', status: 'Active', savedAmount: 0, remainingAmount: 500, targetAmount: 500, targetDate: null, notes: null, version: 1, createdAtUtc: '', updatedAtUtc: '', ...overrides })
const debt = (overrides: Partial<Debt> = {}): Debt => ({ id: 'd1', direction: 'Lent', personName: 'Ali', originalAmount: 300, transactionDate: '2026-01-01', accountId: 'cash', dueDate: null, notes: null,
  status: 'Outstanding', repaidAmount: 0, outstandingAmount: 300, isDueToday: false, isOverdue: false, version: 1, createdAtUtc: '', updatedAtUtc: '', ...overrides })

interface Options {
  goals?: SavingsGoal[]
  debts?: Debt[]
  accounts?: Account[]
  contributions?: Contribution[]
  repayments?: Repayment[]
  extra?: (call: Call) => Response | undefined
}
function fakeApi(options: Options = {}) {
  let goals = options.goals ?? []
  let debts = options.debts ?? []
  let contributions = options.contributions ?? []
  let repayments = options.repayments ?? []
  const mock = mockApi((call) => {
    const custom = options.extra?.(call)
    if (custom) return custom
    const { path, method } = call
    const input = call.body as Record<string, unknown>
    if (path === '/auth/me') return json({ id: 'user', email: 'me@example.com' })
    if (path === '/accounts') return json(options.accounts ?? [account, otherAccount, archivedAccount])
    if (path === '/categories' || path === '/budgets' || path === '/dashboard/monthly') return json([])
    if (path.endsWith('/balance')) return json({ accountId: 'cash', currencyCode: 'PKR', openingBalance: 1000, income: 0, expense: 0, transfersIn: 0, transfersOut: 0, balance: 1000 })
    if (path === '/dashboard/summary') {
      const totals = { from: call.query.from, to: call.query.to, income: 0, expense: 0, net: 0, transactionCount: 0 }
      return json({ current: totals, previous: totals, expenseByCategory: [] })
    }
    if (path === '/transactions') return json({ items: [], page: 1, pageSize: 8, totalCount: 0, totalPages: 1 })
    if (path === '/savings-goals') {
      if (method === 'GET') return json(goals.filter((g) => call.query.includeArchived === 'true' || g.status !== 'Archived'))
      const created = goal({ ...(call.body as GoalInput), remainingAmount: Number(input.targetAmount), id: 'new-goal' })
      goals = [...goals, created]
      return json(created, 201)
    }
    if (path.startsWith('/savings-goals/')) {
      const [, , id, type, contributionId, command] = path.split('/')
      const current = goals.find((g) => g.id === id)
      if (!current) return json({ title: 'Not found' }, 404)
      if (method === 'GET') return json(type === 'contributions' ? contributions : current)
      const updated = { ...current, version: current.version + 1 }
      if (type === 'archive') updated.status = 'Archived'
      else if (type === 'contributions') {
        const reversal = command === 'reverse'
        const original = contributions.find((entry) => entry.id === contributionId)
        const amount = reversal ? original!.amount : Number(input.amount)
        const entry: Contribution = { id: `c${contributions.length + 1}`, requestId: String(input.requestId), kind: reversal ? 'Reversal' : 'Contribution', amount,
          contributionDate: String(input[reversal ? 'reversalDate' : 'contributionDate']), notes: input.notes as string | null, reversesContributionId: original?.id ?? null, isReversed: false, createdAtUtc: '' }
        if (reversal) contributions = contributions.map((c) => c.id === original!.id ? { ...c, isReversed: true } : c)
        contributions = [entry, ...contributions]
        updated.savedAmount += reversal ? -amount : amount
        updated.remainingAmount = Math.max(0, updated.targetAmount - updated.savedAmount)
        updated.status = updated.remainingAmount === 0 ? 'Completed' : 'Active'
        goals = goals.map((g) => g.id === id ? updated : g)
        return json({ goal: updated, contribution: entry, alreadyRecorded: false })
      } else Object.assign(updated, input, { version: updated.version })
      goals = goals.map((g) => g.id === id ? updated : g)
      return json(updated)
    }
    if (path === '/debts') {
      if (method === 'GET') return json(debts)
      const created = debt({ ...(call.body as DebtInput), outstandingAmount: Number(input.originalAmount), id: 'new-debt' })
      debts = [...debts, created]
      return json(created, 201)
    }
    if (path.startsWith('/debts/')) {
      const [, , id, action] = path.split('/')
      const current = debts.find((d) => d.id === id)
      if (!current) return json({ title: 'Not found' }, 404)
      if (method === 'GET') return json(action === 'repayments' ? repayments : current)
      const updated = { ...current, version: current.version + 1 }
      if (action === 'repayments') {
        const amount = Number(input.amount)
        const repayment: Repayment = { id: `r${repayments.length + 1}`, amount, requestId: String(input.requestId), accountId: String(input.accountId), repaymentDate: String(input.repaymentDate), notes: input.notes as string | null, createdAtUtc: '' }
        repayments = [repayment, ...repayments]
        updated.repaidAmount += amount
        updated.outstandingAmount -= amount
        updated.status = updated.outstandingAmount === 0 ? 'Settled' : 'Outstanding'
        debts = debts.map((d) => d.id === id ? updated : d)
        return json({ debt: updated, repayment, alreadyRecorded: false })
      }
      Object.assign(updated, input, { version: updated.version })
      debts = debts.map((d) => d.id === id ? updated : d)
      return json(updated)
    }
    return undefined
  })
  return mock
}

const user = () => userEvent.setup({ delay: null })
const requestId = expect.stringMatching(/^[0-9a-f-]{36}$/i)
const dialog = () => within(screen.getByRole('dialog'))
async function clickAction(name: string) {
  const u = user()
  const button = await screen.findByRole('button', { name })
  await waitFor(() => expect(button).toBeEnabled())
  await u.click(button)
  return u
}
afterEach(() => { vi.unstubAllGlobals(); localStorage.clear() })

describe('savings goal planning', () => {
  it('creates a virtual goal and navigates to its detail without any money write', async () => {
    const api = fakeApi()
    renderApp('/savings-goals')
    await screen.findByText('No savings goals yet')
    const u = user()
    await u.click(screen.getAllByRole('button', { name: 'New goal' })[0]!)
    await u.type(dialog().getByLabelText('Goal name'), 'New laptop')
    await u.type(dialog().getByLabelText('Target amount (PKR)'), '10000')
    await u.click(dialog().getByRole('button', { name: 'Create goal' }))
    await screen.findByRole('heading', { level: 1, name: 'New laptop' })
    expect(api.sent('POST', '/savings-goals')[0]?.body).toEqual({ name: 'New laptop', targetAmount: 10000, targetDate: null, notes: null })
    expect(api.sent('POST', '/transactions')).toHaveLength(0)
  })

  it('adds a full contribution then reverses it once, with the original preserved', async () => {
    const api = fakeApi({ goals: [goal()] })
    renderApp('/savings-goals/g1')
    const u = await clickAction('Add contribution')
    await u.type(dialog().getByLabelText('Amount (PKR)'), '500')
    await u.click(dialog().getByRole('button', { name: 'Add contribution' }))
    await screen.findByText('Completed')
    expect(api.sent('POST', '/savings-goals/g1/contributions')[0]?.body).toEqual({ amount: 500, contributionDate: pakistanToday(), notes: null, requestId, version: 1 })
    await u.click(await screen.findByRole('button', { name: 'Reverse' }))
    expect(dialog().getByText(/reverse the full Rs 500.00/i)).toBeInTheDocument()
    await u.click(dialog().getByRole('button', { name: 'Reverse contribution' }))
    await screen.findByText('Reversed')
    expect(screen.getByText('Reversal')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Reverse' })).not.toBeInTheDocument()
    expect(api.sent('POST', '/savings-goals/g1/contributions/c1/reverse')[0]?.body).toEqual({ requestId, reversalDate: pakistanToday(), notes: null, version: 2 })
    expect(api.sent('POST', '/transactions')).toHaveLength(0)
    expect(screen.getByRole('progressbar')).toHaveAttribute('aria-valuenow', '0')
  })

  it('edits goal metadata with the version and archives without deleting history', async () => {
    const api = fakeApi({ goals: [goal()] })
    renderApp('/savings-goals/g1')
    const u = await clickAction('Edit goal')
    await u.clear(dialog().getByLabelText('Goal name'))
    await u.type(dialog().getByLabelText('Goal name'), 'Rainy day')
    await u.click(dialog().getByRole('button', { name: 'Save changes' }))
    await screen.findByRole('heading', { level: 1, name: 'Rainy day' })
    expect(api.sent('PUT', '/savings-goals/g1')[0]?.body).toMatchObject({ name: 'Rainy day', version: 1 })
    await u.click(screen.getByRole('button', { name: 'Archive' }))
    await u.click(within(screen.getByRole('alertdialog')).getByRole('button', { name: 'Archive goal' }))
    await screen.findByText('Archived')
    expect(screen.queryByRole('button', { name: 'Add contribution' })).not.toBeInTheDocument()
    expect(api.sent('POST', '/savings-goals/g1/archive')[0]?.body).toEqual({ version: 2 })
  })

  it('shows archived goals only when requested', async () => {
    const api = fakeApi({ goals: [goal({ status: 'Archived' })] })
    renderApp('/savings-goals')
    await screen.findByText('No savings goals yet')
    await user().click(screen.getByRole('checkbox', { name: 'Show archived' }))
    await screen.findByRole('link', { name: 'Emergency fund' })
    expect(api.sent('GET', '/savings-goals').at(-1)?.query).toEqual({ includeArchived: 'true' })
  })

  it('rejects malformed optional dates rather than quietly saving a prior date', async () => {
    const api = fakeApi({ goals: [goal()] })
    renderApp('/savings-goals/g1')
    const u = await clickAction('Edit goal')
    await u.type(dialog().getByLabelText('Target date (optional)'), '31 Feb 2026')
    await u.click(dialog().getByRole('button', { name: 'Save changes' }))
    expect(dialog().getByText('Enter a valid date.')).toBeInTheDocument()
    expect(api.sent('PUT', '/savings-goals/g1')).toHaveLength(0)
  })
})

describe('debt management', () => {
  it('records borrowed money with an active account and safely identifies a cash inflow', async () => {
    const api = fakeApi()
    renderApp('/debts')
    const u = await clickAction('Record debt')
    await u.selectOptions(dialog().getByLabelText('Direction'), 'Borrowed')
    await u.type(dialog().getByLabelText('Person or organisation'), 'Sara')
    await u.type(dialog().getByLabelText('Original amount (PKR)'), '700')
    expect(dialog().queryByRole('option', { name: 'Archived wallet' })).not.toBeInTheDocument()
    await u.selectOptions(dialog().getByLabelText('Account'), 'cash')
    expect(dialog().getByText(/Rs 700.00 will enter Cash wallet/)).toBeInTheDocument()
    await u.click(dialog().getByRole('button', { name: 'Record debt' }))
    await screen.findByRole('heading', { level: 1, name: 'Sara' })
    expect(api.sent('POST', '/debts')[0]?.body).toEqual({ requestId, direction: 'Borrowed', personName: 'Sara', originalAmount: 700, accountId: 'cash', transactionDate: pakistanToday(), dueDate: null, notes: null })
    expect(api.sent('POST', '/transactions')).toHaveLength(0)
  })

  it('retries an unconfirmed debt creation without sending another identity', async () => {
    let tries = 0
    const api = fakeApi({ extra: (call) => {
      if (call.method === 'POST' && call.path === '/debts' && ++tries === 1) return json({}, 503)
    } })
    renderApp('/debts')
    const u = await clickAction('Record debt')
    await u.type(dialog().getByLabelText('Person or organisation'), 'Ali')
    await u.type(dialog().getByLabelText('Original amount (PKR)'), '120')
    await u.selectOptions(dialog().getByLabelText('Account'), 'cash')
    await u.click(dialog().getByRole('button', { name: 'Record debt' }))
    await dialog().findByText(/result could not be confirmed/i)
    expect(dialog().getByLabelText('Original amount (PKR)')).toBeDisabled()
    await u.click(dialog().getByRole('button', { name: 'Retry safely' }))
    await screen.findByRole('heading', { level: 1, name: 'Ali' })
    const writes = api.sent('POST', '/debts')
    expect(writes).toHaveLength(2)
    expect(writes[0]?.body).toEqual(writes[1]?.body)
  })

  it('records partial and full repayments, blocks overpayments, and refreshes history', async () => {
    const api = fakeApi({ debts: [debt({ direction: 'Borrowed' })] })
    renderApp('/debts/d1')
    const u = await clickAction('Record repayment')
    await u.clear(dialog().getByLabelText('Amount (PKR)'))
    await u.type(dialog().getByLabelText('Amount (PKR)'), '301')
    await u.click(dialog().getByRole('button', { name: 'Record repayment' }))
    expect(dialog().getByText(/amount cannot exceed Rs 300.00/i)).toBeInTheDocument()
    expect(api.sent('POST', '/debts/d1/repayments')).toHaveLength(0)
    await u.clear(dialog().getByLabelText('Amount (PKR)'))
    await u.type(dialog().getByLabelText('Amount (PKR)'), '100')
    await u.selectOptions(dialog().getByLabelText('Account'), 'bank')
    expect(dialog().getByText(/Rs 100.00 will leave Bank account/)).toBeInTheDocument()
    await u.click(dialog().getByRole('button', { name: 'Record repayment' }))
    await screen.findByText('Repayment paid')
    expect(api.sent('POST', '/debts/d1/repayments')[0]?.body).toEqual({ amount: 100, accountId: 'bank', repaymentDate: pakistanToday(), notes: null, requestId, version: 1 })
    await waitFor(() => expect(screen.getByRole('progressbar')).toHaveAttribute('aria-valuenow', '33'))
    await u.click(screen.getByRole('button', { name: 'Record repayment' }))
    await u.type(dialog().getByLabelText('Amount (PKR)'), '200')
    await u.click(dialog().getByRole('button', { name: 'Record repayment' }))
    await screen.findByText('Settled')
    expect(screen.queryByRole('button', { name: 'Record repayment' })).not.toBeInTheDocument()
    expect(api.sent('POST', '/debts/d1/repayments')[1]?.body).toMatchObject({ amount: 200, version: 2 })
    expect(api.sent('POST', '/transactions')).toHaveLength(0)
  })

  it('retries an ambiguous response with the exact same request ID and payload', async () => {
    let tries = 0
    const api = fakeApi({ debts: [debt()], extra: (call) => {
      if (call.method === 'POST' && call.path === '/debts/d1/repayments' && ++tries === 1) return json({}, 503)
    } })
    renderApp('/debts/d1')
    const u = await clickAction('Record repayment')
    await u.type(dialog().getByLabelText('Amount (PKR)'), '75')
    await u.click(dialog().getByRole('button', { name: 'Record repayment' }))
    await dialog().findByText(/result could not be confirmed/i)
    expect(dialog().getByLabelText('Amount (PKR)')).toBeDisabled()
    await u.click(dialog().getByRole('button', { name: 'Retry safely' }))
    await screen.findByText('Repayment received')
    const writes = api.sent('POST', '/debts/d1/repayments')
    expect(writes).toHaveLength(2)
    expect(writes[0]?.body).toEqual(writes[1]?.body)
  })

  it('shows conflict guidance before allowing a new versioned attempt', async () => {
    const api = fakeApi({ debts: [debt()], extra: (call) => call.method === 'PUT' && call.path === '/debts/d1' ? json({ detail: 'This debt changed.' }, 409) : undefined })
    renderApp('/debts/d1')
    const u = await clickAction('Edit details')
    expect(dialog().queryByLabelText('Original amount (PKR)')).not.toBeInTheDocument()
    await u.clear(dialog().getByLabelText('Person or organisation'))
    await u.type(dialog().getByLabelText('Person or organisation'), 'Ali Khan')
    await u.click(dialog().getByRole('button', { name: 'Save changes' }))
    await dialog().findByText(/close and review the latest record/i)
    expect(dialog().getByRole('button', { name: 'Save changes' })).toBeDisabled()
    expect(api.sent('PUT', '/debts/d1')[0]?.body).toEqual({ personName: 'Ali Khan', dueDate: null, notes: null, version: 1 })
  })

  it('blocks debt creation with no active accounts', async () => {
    fakeApi({ accounts: [archivedAccount] })
    renderApp('/debts')
    await screen.findByText(/an active account is required/i)
    expect(screen.getByRole('button', { name: 'Record debt' })).toBeDisabled()
  })

  it('filters due/overdue debts from the dashboard and excludes settled rows from outstanding totals', async () => {
    fakeApi({ goals: [goal({ savedAmount: 100, remainingAmount: 400 })], debts: [
      debt({ isOverdue: true, dueDate: '2026-01-02' }),
      debt({ id: 'd2', personName: 'Sara', direction: 'Borrowed', originalAmount: 150, outstandingAmount: 150 }),
      debt({ id: 'd3', personName: 'Settled friend', status: 'Settled', repaidAmount: 300, outstandingAmount: 0 }),
    ] })
    renderApp('/dashboard')
    await screen.findByRole('link', { name: 'Emergency fund' })
    expect(screen.getByRole('progressbar', { name: 'Emergency fund progress' })).toHaveAttribute('aria-valuenow', '20')
    await screen.findByRole('link', { name: 'Ali' })
    expect(screen.queryByRole('link', { name: 'Settled friend' })).not.toBeInTheDocument()
    expect(screen.getByText('Rs 300.00', { selector: 'dd' })).toBeInTheDocument()
    expect(screen.getByText('Rs 150.00', { selector: 'dd' })).toBeInTheDocument()
    await user().click(screen.getByRole('link', { name: /1 debt needs attention/i }))
    await screen.findByRole('heading', { level: 1, name: 'Debts' })
    expect(screen.getByRole('combobox', { name: 'Status' })).toHaveValue('Attention')
    expect(await screen.findByRole('link', { name: 'Ali' })).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Sara' })).not.toBeInTheDocument()
  })
})
