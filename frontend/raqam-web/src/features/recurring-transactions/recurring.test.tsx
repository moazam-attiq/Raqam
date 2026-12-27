import { act, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { focusManager } from '@tanstack/react-query'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { json, mockApi } from '@/test/api-mock'
import type { Call } from '@/test/api-mock'
import { renderApp } from '@/test/render-app'
import type { Account } from '@/features/accounts/accounts-api'
import type { Category } from '@/features/categories/categories-api'
import type { RecurringInput, RecurringSchedule } from './recurring-api'
import { observedPosting } from './recurring-api'
import { pakistanToday } from './recurring-display'

const ROOT = '/recurring-transactions'
const account: Account = {
  id: 'cash', name: 'Cash', accountType: 'Cash', openingBalance: 1000, currencyCode: 'PKR',
  institutionName: null, isArchived: false, createdAtUtc: '', updatedAtUtc: '', version: 1,
}
const category = (id: string, name: string, type: Category['type'], isArchived = false): Category => ({
  id, name, type, isArchived, parentCategoryId: null, colour: null, icon: null, createdAtUtc: '', updatedAtUtc: '', version: 1,
})
const food = category('food', 'Food', 'Expense')
const salary = category('salary', 'Salary', 'Income')
const archived = category('old-category', 'Old category', 'Expense', true)
const schedule = (overrides: Partial<RecurringSchedule> = {}): RecurringSchedule => ({
  id: 'r1', name: 'Weekly groceries', type: 'Expense', amount: 250, accountId: account.id, categoryId: food.id,
  frequency: 'Weekly', startDate: '2026-12-14', endDate: null, nextOccurrenceDate: '2026-12-21',
  lastResolvedOccurrence: null, lastGeneratedOccurrence: null, status: 'Active',
  createdAtUtc: '', updatedAtUtc: '', version: 3, needsReview: false, dueToday: false, blockedReason: null,
  ...overrides,
})
const missed = schedule({ id: 'r2', name: 'Missed rent', nextOccurrenceDate: '2026-12-10', needsReview: true })
const blocked = schedule({ id: 'r3', name: 'Blocked bill', nextOccurrenceDate: '2026-12-17', dueToday: true, blockedReason: 'InsufficientBalance' })

interface Options {
  accounts?: Account[]
  categories?: Category[]
  extra?: (call: Call) => Response | undefined
}

function fakeApi(initial: RecurringSchedule[] = [], options: Options = {}) {
  let items = [...initial]
  const api = mockApi((call) => {
    const custom = options.extra?.(call)
    if (custom) return custom
    const { path, method } = call
    if (path === '/auth/me') return json({ id: 'user', email: 'me@example.com' })
    if (path === '/accounts') return json(options.accounts ?? [account, { ...account, id: 'old-account', name: 'Old account', isArchived: true }])
    if (path === '/categories') return json(options.categories ?? [food, salary, archived])
    if (path === '/accounts/cash/balance' || path === '/accounts/old-account/balance') return json({ accountId: account.id, currencyCode: 'PKR', openingBalance: 1000, income: 0, expense: 0, transfersIn: 0, transfersOut: 0, balance: 1000 })
    if (path === '/dashboard/summary') {
      const totals = { from: call.query.from, to: call.query.to, income: 0, expense: 0, net: 0, transactionCount: 0 }
      return json({ current: totals, previous: totals, expenseByCategory: [] })
    }
    if (path === '/dashboard/monthly' || path === '/budgets') return json([])
    if (path === '/transactions') return json({ items: [], page: 1, pageSize: 8, totalCount: 0, totalPages: 1 })
    if (path === ROOT && method === 'GET') return json(items)
    if (path === ROOT && method === 'POST') {
      const input = call.body as RecurringInput
      const created = schedule({ ...input, id: 'new', nextOccurrenceDate: input.startDate, version: 1 })
      items.push(created)
      return json(created, 201)
    }
    if (path.startsWith(ROOT + '/')) {
      const [, id, action] = path.slice(ROOT.length).split('/')
      const current = items.find((item) => item.id === id)
      if (!current) return json({ title: 'Not found' }, 404)
      if (method === 'GET') return json(current)
      if (method === 'PUT') {
        const updated = { ...current, ...(call.body as RecurringInput), version: current.version + 1 }
        items = items.map((item) => item.id === id ? updated : item)
        return json(updated)
      }
      const next: RecurringSchedule = { ...current, version: current.version + 1 }
      if (action === 'pause') next.status = 'Paused'
      if (action === 'resume') next.status = 'Active'
      if (action === 'cancel') { next.status = 'Cancelled'; next.nextOccurrenceDate = null }
      if (action === 'generate' || action === 'skip') {
        next.lastResolvedOccurrence = current.nextOccurrenceDate
        if (action === 'generate') next.lastGeneratedOccurrence = current.nextOccurrenceDate
        next.nextOccurrenceDate = '2026-12-21'
        next.needsReview = false
        next.dueToday = false
        next.blockedReason = null
      }
      items = items.map((item) => item.id === id ? next : item)
      if (action === 'generate' || action === 'skip') return json({ status: action === 'generate' ? 'Generated' : 'Skipped', schedule: next, transactionId: action === 'generate' ? 't1' : null })
      return json(next)
    }
    return undefined
  })
  return { ...api, replace: (list: RecurringSchedule[]) => { items = list } }
}

async function row(name: string) {
  const heading = await screen.findByRole('heading', { name })
  return within(heading.closest('li')!)
}

async function openNew() {
  const user = userEvent.setup({ delay: null })
  const button = await screen.findByRole('button', { name: 'New schedule' })
  await waitFor(() => expect(button).toBeEnabled())
  await user.click(button)
  const dialog = within(screen.getByRole('dialog'))
  return { user, dialog }
}

async function fillExpense(user: ReturnType<typeof userEvent.setup>, dialog: ReturnType<typeof within>) {
  await user.type(dialog.getByLabelText('Name'), 'Internet')
  await user.type(dialog.getByLabelText('Amount (PKR)'), '1800.50')
  await user.selectOptions(dialog.getByLabelText('Category'), food.id)
}

afterEach(() => {
  vi.unstubAllGlobals()
  focusManager.setFocused(undefined)
})

describe('Recurring transaction screens', () => {
  it('shows attention first, then upcoming, paused and closed, with date and status', async () => {
    fakeApi([schedule(), schedule({ id: 'r4', name: 'Paused subscription', status: 'Paused' }), blocked, missed, schedule({ id: 'r5', name: 'Finished', status: 'Completed', nextOccurrenceDate: null })])
    renderApp(ROOT)
    const list = within(await screen.findByRole('list', { name: 'Recurring schedules' }))
    expect(list.getAllByRole('heading').map((item) => item.textContent)).toEqual(['Missed rent', 'Blocked bill', 'Weekly groceries', 'Paused subscription', 'Finished'])
    expect((await row('Blocked bill')).getByText(/Not enough available balance/)).toBeInTheDocument()
    expect((await row('Paused subscription')).queryByRole('button', { name: 'Post now' })).not.toBeInTheDocument()
    expect((await row('Finished')).queryByRole('button', { name: 'Edit' })).not.toBeInTheDocument()
    expect((await row('Weekly groceries')).getByText('21 Dec 2026')).toBeInTheDocument()
  })

  it('opens the attention filter directly from its URL and lets the user change it', async () => {
    fakeApi([schedule(), missed, blocked])
    renderApp(ROOT + '?status=attention')
    await row('Missed rent')
    expect(screen.queryByRole('heading', { name: 'Weekly groceries' })).not.toBeInTheDocument()
    await userEvent.setup().selectOptions(screen.getByLabelText('Filter schedules'), 'all')
    expect(await screen.findByRole('heading', { name: 'Weekly groceries' })).toBeInTheDocument()
  })

  it('creates a monthly schedule with positive PKR amount, optional end and PKT default date', async () => {
    const api = fakeApi()
    renderApp(ROOT)
    const { user, dialog } = await openNew()
    expect(dialog.getByLabelText('Start date')).not.toHaveValue('')
    expect(dialog.getByLabelText('Account')).toHaveValue(account.id)
    expect(dialog.queryByRole('option', { name: 'Old account' })).not.toBeInTheDocument()
    expect(dialog.queryByRole('option', { name: 'Old category' })).not.toBeInTheDocument()
    expect(dialog.queryByRole('option', { name: 'Transfer' })).not.toBeInTheDocument()
    await fillExpense(user, dialog)
    await user.click(dialog.getByRole('button', { name: 'Create schedule' }))
    expect(await screen.findByRole('heading', { name: 'Internet' })).toBeInTheDocument()
    expect(api.sent('POST', ROOT)[0]?.body).toEqual({
      name: 'Internet', amount: 1800.5, accountId: account.id, categoryId: food.id, type: 'Expense',
      frequency: 'Monthly', startDate: pakistanToday(), endDate: null,
    })
  })

  it('changes to income and clears the incompatible category', async () => {
    const api = fakeApi()
    renderApp(ROOT)
    const { user, dialog } = await openNew()
    await fillExpense(user, dialog)
    await user.selectOptions(dialog.getByLabelText('Type'), 'Income')
    expect(dialog.getByLabelText('Category')).toHaveValue('')
    expect(dialog.queryByRole('option', { name: 'Food' })).not.toBeInTheDocument()
    await user.selectOptions(dialog.getByLabelText('Category'), salary.id)
    await user.click(dialog.getByRole('button', { name: 'Create schedule' }))
    await waitFor(() => expect(api.sent('POST', ROOT)[0]?.body).toMatchObject({ type: 'Income', categoryId: salary.id }))
  })

  it('rejects invalid date drafts including optional end rather than saving a previous value', async () => {
    const api = fakeApi()
    renderApp(ROOT)
    const { user, dialog } = await openNew()
    await fillExpense(user, dialog)
    await user.type(dialog.getByLabelText('End date (optional)'), '31 Feb 2026')
    await user.click(dialog.getByRole('button', { name: 'Create schedule' }))
    expect(await dialog.findByText('Choose a valid end date or leave it blank.')).toBeInTheDocument()
    expect(api.sent('POST', ROOT)).toHaveLength(0)
    await user.clear(dialog.getByLabelText('End date (optional)'))
    await user.clear(dialog.getByLabelText('Start date'))
    await user.type(dialog.getByLabelText('Start date'), '31 Feb 2026')
    await user.click(dialog.getByRole('button', { name: 'Create schedule' }))
    expect(await dialog.findByText('Choose a valid start date.')).toBeInTheDocument()
    expect(api.sent('POST', ROOT)).toHaveLength(0)
  })

  it('validates positive amount and inclusive end date', async () => {
    const api = fakeApi()
    renderApp(ROOT)
    const { user, dialog } = await openNew()
    await fillExpense(user, dialog)
    await user.clear(dialog.getByLabelText('Amount (PKR)'))
    await user.type(dialog.getByLabelText('Amount (PKR)'), '0')
    await user.clear(dialog.getByLabelText('Start date'))
    await user.type(dialog.getByLabelText('Start date'), '20 Dec 2026')
    await user.type(dialog.getByLabelText('End date (optional)'), '19 Dec 2026')
    await user.click(dialog.getByRole('button', { name: 'Create schedule' }))
    expect(await dialog.findByText('Enter an amount above 0, with up to 2 decimals.')).toBeInTheDocument()
    expect(dialog.getByText('End date cannot be before the start date.')).toBeInTheDocument()
    expect(api.sent('POST', ROOT)).toHaveLength(0)
  })

  it('edits with the version seen at opening and active replacement reference', async () => {
    const api = fakeApi([schedule({ accountId: 'old-account', categoryId: archived.id })])
    renderApp(ROOT)
    const user = userEvent.setup({ delay: null })
    const edit = (await row('Weekly groceries')).getByRole('button', { name: 'Edit' })
    await waitFor(() => expect(edit).toBeEnabled())
    await user.click(edit)
    const dialog = within(screen.getByRole('dialog'))
    expect(dialog.getByLabelText('Account')).toHaveValue('')
    expect(dialog.getByLabelText('Category')).toHaveValue('')
    await user.selectOptions(dialog.getByLabelText('Account'), account.id)
    await user.selectOptions(dialog.getByLabelText('Category'), food.id)
    await user.click(dialog.getByRole('button', { name: 'Save changes' }))
    await waitFor(() => expect(api.sent('PUT', ROOT + '/r1')[0]?.body).toMatchObject({ version: 3, accountId: account.id, categoryId: food.id }))
  })

  it('offers to load latest when an edit conflicts with automatic posting', async () => {
    let conflict = true
    const api = fakeApi([schedule()], { extra: (call) => {
      if (call.method === 'PUT' && conflict) {
        conflict = false
        return json({ detail: 'This recurring transaction changed. Reload it and try again.' }, 409)
      }
      return undefined
    } })
    renderApp(ROOT)
    const user = userEvent.setup({ delay: null })
    const edit = (await row('Weekly groceries')).getByRole('button', { name: 'Edit' })
    await waitFor(() => expect(edit).toBeEnabled())
    await user.click(edit)
    let dialog = within(screen.getByRole('dialog'))
    api.replace([schedule({ version: 4, amount: 300 })])
    await user.click(dialog.getByRole('button', { name: 'Save changes' }))
    await user.click(await dialog.findByRole('button', { name: 'Load latest' }))
    await waitFor(() => expect(screen.getByLabelText('Amount (PKR)')).toHaveValue('300.00'))
    dialog = within(screen.getByRole('dialog'))
    await user.click(dialog.getByRole('button', { name: 'Save changes' }))
    await waitFor(() => expect(api.sent('PUT', ROOT + '/r1')[1]?.body).toMatchObject({ version: 4 }))
  })

  it.each([
    ['Post now', 'Post transaction', 'generate', 'Recurring transaction posted'],
    ['Skip', 'Skip occurrence', 'skip', 'Occurrence skipped'],
  ])('confirms %s with the original next date and version', async (button, confirm, command, message) => {
    const api = fakeApi([missed])
    renderApp(ROOT)
    const user = userEvent.setup()
    await user.click((await row(missed.name)).getByRole('button', { name: button }))
    const dialog = within(screen.getByRole('alertdialog'))
    expect(dialog.getByText(/10 Dec 2026/)).toBeInTheDocument()
    expect(api.sent('POST', ROOT + '/r2/' + command)).toHaveLength(0)
    await user.click(dialog.getByRole('button', { name: confirm }))
    expect(await screen.findByText(message)).toBeInTheDocument()
    expect(api.sent('POST', ROOT + '/r2/' + command)[0]?.body).toEqual({ occurrenceDate: '2026-12-10', version: 3 })
    expect((await row(missed.name)).getByText('21 Dec 2026')).toBeInTheDocument()
  })

  it('keeps the confirmed occurrence date when a poll advances the schedule', async () => {
    const api = fakeApi([missed], { extra: (call) => call.path.endsWith('/generate')
      ? json({ status: 'AlreadyResolved', schedule: { ...missed, nextOccurrenceDate: '2026-12-21' }, transactionId: null }) : undefined })
    renderApp(ROOT)
    const user = userEvent.setup()
    await user.click((await row(missed.name)).getByRole('button', { name: 'Post now' }))
    api.replace([{ ...missed, nextOccurrenceDate: '2026-12-21', lastResolvedOccurrence: '2026-12-10', lastGeneratedOccurrence: '2026-12-10', needsReview: false, version: 4 }])
    act(() => { focusManager.setFocused(false); focusManager.setFocused(true) })
    expect(await screen.findByText('21 Dec 2026')).toBeInTheDocument()
    const dialog = within(screen.getByRole('alertdialog'))
    expect(dialog.getByText(/10 Dec 2026/)).toBeInTheDocument()
    await user.click(dialog.getByRole('button', { name: 'Post transaction' }))
    expect(await screen.findByText(/This occurrence was already resolved/)).toBeInTheDocument()
    expect(api.sent('POST', ROOT + '/r2/generate')[0]?.body).toEqual({ occurrenceDate: '2026-12-10', version: 3 })
  })

  it('leaves a blocked occurrence unresolved if posting is refused', async () => {
    const api = fakeApi([blocked], { extra: (call) => call.path.endsWith('/generate')
      ? json({ detail: 'Cash has insufficient available balance.' }, 400) : undefined })
    renderApp(ROOT)
    const user = userEvent.setup()
    expect((await row(blocked.name)).getByText('Blocked')).toBeInTheDocument()
    await user.click((await row(blocked.name)).getByRole('button', { name: 'Post now' }))
    await user.click(within(screen.getByRole('alertdialog')).getByRole('button', { name: 'Post transaction' }))
    expect(await screen.findByText('Cash has insufficient available balance.')).toBeInTheDocument()
    expect(api.sent('POST', ROOT + '/r3/generate')).toHaveLength(1)
    expect((await row(blocked.name)).getByText('17 Dec 2026')).toBeInTheDocument()
    expect((await row(blocked.name)).getByRole('button', { name: 'Post now' })).toBeEnabled()
  })

  it('labels a generated transaction in the normal ledger list', async () => {
    fakeApi([], { extra: (call) => call.path === '/transactions' ? json({
      items: [{ id: 't1', type: 'Expense', amount: 250, transactionDate: '2026-12-17', sourceAccountId: account.id,
        destinationAccountId: null, categoryId: food.id, description: 'Posted groceries', merchant: null,
        recurringTransactionId: 'r1', recurringOccurrenceDate: '2026-12-17', createdAtUtc: '', updatedAtUtc: '', version: 1 }],
      page: 1, pageSize: 20, totalCount: 1, totalPages: 1,
    }) : undefined })
    renderApp('/transactions')
    const posted = await screen.findByText('Posted groceries')
    expect(within(posted.closest('tr')!).getByText('Recurring')).toBeInTheDocument()
  })

  it('handles an already-resolved response without claiming another posting', async () => {
    const api = fakeApi([missed], { extra: (call) => call.path.endsWith('/generate')
      ? json({ status: 'AlreadyResolved', schedule: { ...missed, nextOccurrenceDate: '2026-12-21' }, transactionId: null }) : undefined })
    renderApp(ROOT)
    const user = userEvent.setup()
    await user.click((await row(missed.name)).getByRole('button', { name: 'Post now' }))
    await user.click(within(screen.getByRole('alertdialog')).getByRole('button', { name: 'Post transaction' }))
    expect(await screen.findByText(/This occurrence was already resolved/)).toBeInTheDocument()
    expect(api.sent('POST', ROOT + '/r2/generate')).toHaveLength(1)
    expect(screen.queryByText('Recurring transaction posted')).not.toBeInTheDocument()
  })

  it('pauses, resumes and permanently cancels via confirmations', async () => {
    const api = fakeApi([schedule()])
    renderApp(ROOT)
    const user = userEvent.setup()
    await user.click((await row('Weekly groceries')).getByRole('button', { name: 'Pause' }))
    await user.click(within(screen.getByRole('alertdialog')).getByRole('button', { name: 'Pause schedule' }))
    await user.click(await (await row('Weekly groceries')).findByRole('button', { name: 'Resume' }))
    await user.click(within(screen.getByRole('alertdialog')).getByRole('button', { name: 'Resume schedule' }))
    await waitFor(() => expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument())
    await user.click((await row('Weekly groceries')).getByRole('button', { name: 'Cancel schedule' }))
    await user.click(within(screen.getByRole('alertdialog')).getByRole('button', { name: 'Cancel schedule' }))
    expect(await (await row('Weekly groceries')).findByText('Cancelled')).toBeInTheDocument()
    expect(api.sent('POST', ROOT + '/r1/pause')[0]?.body).toEqual({ version: 3 })
    expect(api.sent('POST', ROOT + '/r1/resume')[0]?.body).toEqual({ version: 4 })
    expect(api.sent('POST', ROOT + '/r1/cancel')[0]?.body).toEqual({ version: 5 })
    expect((await row('Weekly groceries')).queryByRole('button', { name: 'Resume' })).not.toBeInTheDocument()
  })

  it('shows a creation precondition with links when no active references exist', async () => {
    fakeApi([], { accounts: [], categories: [] })
    renderApp(ROOT)
    expect(await screen.findByText('No recurring transactions yet')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'New schedule' })).toBeDisabled()
    expect(await screen.findByRole('link', { name: 'account' })).toHaveAttribute('href', '/accounts')
  })

  it('gives a retry action when the schedule list fails', async () => {
    let failed = true
    const api = fakeApi([schedule()], { extra: (call) => call.path === ROOT && failed ? json({ title: 'Server unavailable' }, 500) : undefined })
    renderApp(ROOT)
    const retry = await screen.findByRole('button', { name: 'Try again' })
    failed = false
    await userEvent.setup().click(retry)
    expect(await screen.findByRole('heading', { name: 'Weekly groceries' })).toBeInTheDocument()
    expect(api.sent('GET', ROOT).length).toBeGreaterThanOrEqual(2)
  })
})

describe('Recurring dashboard reminders', () => {
  it('lists active upcoming and action-needed schedules, excluding paused/closed, and links to review', async () => {
    fakeApi([schedule(), missed, blocked, schedule({ id: 'p', name: 'Paused item', status: 'Paused' })])
    renderApp('/dashboard')
    expect(await screen.findByText('2 schedules need attention')).toBeInTheDocument()
    expect(screen.getByText('Missed rent')).toBeInTheDocument()
    expect(screen.getByText('Weekly groceries')).toBeInTheDocument()
    expect(screen.queryByText('Paused item')).not.toBeInTheDocument()
    await userEvent.setup().click(screen.getByRole('link', { name: 'Review missed or blocked dates' }))
    expect(await screen.findByRole('heading', { name: 'Missed rent' })).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Weekly groceries' })).not.toBeInTheDocument()
  })

  it('refreshes ledger and dashboard queries when refocusing reveals automatic posting', async () => {
    const api = fakeApi([schedule()])
    renderApp('/dashboard')
    await screen.findByText('Weekly groceries')
    await waitFor(() => expect(api.sent('GET', '/transactions')).toHaveLength(1))
    api.replace([schedule({ nextOccurrenceDate: '2026-12-28', lastGeneratedOccurrence: '2026-12-21', lastResolvedOccurrence: '2026-12-21', version: 4 })])
    act(() => { focusManager.setFocused(false); focusManager.setFocused(true) })
    expect(await screen.findByText('28 Dec 2026 · Weekly')).toBeInTheDocument()
    await waitFor(() => {
      expect(api.sent('GET', '/transactions').length).toBeGreaterThan(1)
      expect(api.sent('GET', '/dashboard/summary').length).toBeGreaterThan(1)
      expect(api.sent('GET', '/accounts/cash/balance').length).toBeGreaterThan(1)
      expect(api.sent('GET', '/budgets').length).toBeGreaterThan(1)
    })
  })
})

describe('Recurring display helpers', () => {
  it('uses the Pakistan calendar boundary rather than the host date', () => {
    expect(pakistanToday(new Date('2026-12-17T18:59:59Z'))).toBe('2026-12-17')
    expect(pakistanToday(new Date('2026-12-17T19:00:00Z'))).toBe('2026-12-18')
  })

  it('detects a newly generated date but not a skip, edit, or initial load', () => {
    const old = [schedule()]
    expect(observedPosting(undefined, old)).toBe(false)
    expect(observedPosting(old, [schedule({ version: 4, lastResolvedOccurrence: '2026-12-21' })])).toBe(false)
    expect(observedPosting(old, [schedule({ lastGeneratedOccurrence: '2026-12-21' })])).toBe(true)
  })
})
