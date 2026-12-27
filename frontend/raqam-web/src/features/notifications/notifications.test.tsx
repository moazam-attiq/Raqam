import { focusManager } from '@tanstack/react-query'
import { act, configure, getConfig, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterAll, afterEach, beforeAll, describe, expect, it, vi } from 'vitest'
import { json, mockApi } from '@/test/api-mock'
import type { Call } from '@/test/api-mock'
import { renderApp } from '@/test/render-app'
import type { NotificationItem, NotificationSettings } from './notifications-api'

// These integration-style UI cases wait for several independent server queries.
// Keep the assertions bounded without assuming a low-load machine.
const originalAsyncTimeout = getConfig().asyncUtilTimeout
beforeAll(() => configure({ asyncUtilTimeout: 5000 }))
afterAll(() => configure({ asyncUtilTimeout: originalAsyncTimeout }))

const ROOT = '/notifications'
const PREFERENCES = '/notification-preferences'
const initialSettings: NotificationSettings = {
  budgetWarningEnabled: true, budgetWarningPercent: 80, budgetLimitEnabled: true,
  recurringUpcomingEnabled: true, recurringLeadDays: 3, debtDueEnabled: true, debtLeadDays: 0,
  debtOverdueEnabled: true, savingsMilestoneEnabled: true, savingsMilestonePercent: 50,
}
const item = (overrides: Partial<NotificationItem> = {}): NotificationItem => ({
  id: 'n1', type: 'BudgetWarning', title: 'Budget warning', message: 'Food budget has reached 80% of its limit.',
  relatedEntityId: 'b1', isRead: false, createdAtUtc: '2026-11-30T19:00:00Z', readAtUtc: null, ...overrides,
})
const debt = item({ id: 'n2', type: 'DebtOverdue', title: 'Debt repayment overdue', message: 'Payment to Friend was due.', relatedEntityId: 'd1' })
const goal = item({ id: 'n3', type: 'SavingsMilestone', title: 'Savings milestone reached', message: 'Emergency has reached 50%.', relatedEntityId: 'g1', isRead: true, readAtUtc: '2026-12-02T12:00:00Z' })

function fixture(initial: NotificationItem[] = [item(), debt, goal], extra?: (call: Call) => Response | undefined) {
  let items = initial.slice()
  let settings = { ...initialSettings }
  const mock = mockApi((call) => {
    const override = extra?.(call)
    if (override) return override
    if (call.path === '/auth/me') return json({ id: 'owner', email: 'test@example.test' })
    const unreadCount = () => items.filter((n) => !n.isRead).length
    if (call.method === 'GET' && call.path === ROOT) {
      const page = Number(call.query.page ?? '1')
      const pageSize = Number(call.query.pageSize ?? '20')
      const filtered = call.query.unreadOnly === 'true' ? items.filter((n) => !n.isRead) : items
      return json({ items: filtered.slice((page - 1) * pageSize, page * pageSize), page, pageSize, totalCount: filtered.length, totalPages: Math.ceil(filtered.length / pageSize), unreadCount: unreadCount() })
    }
    if (call.method === 'POST' && call.path === `${ROOT}/refresh`) return json({ createdCount: 0, unreadCount: unreadCount() })
    if (call.method === 'POST' && call.path.startsWith(`${ROOT}/`) && (call.path.endsWith('/read') || call.path.endsWith('/read-all'))) {
      items = items.map((n) => call.path.endsWith('/read-all') || call.path === `${ROOT}/${n.id}/read` ? { ...n, isRead: true, readAtUtc: '2026-12-27T12:00:00Z' } : n)
      return json({ unreadCount: unreadCount() })
    }
    if (call.path === PREFERENCES) {
      if (call.method === 'PUT') settings = call.body as NotificationSettings
      return json(settings)
    }
  })
  return { ...mock, add: (n: NotificationItem) => { items = [n, ...items] } }
}

async function waitForBadge(count: number) {
  await waitFor(() => expect(screen.getAllByRole('link', { name: `Notifications, ${count} unread` })).toHaveLength(2))
}

afterEach(() => {
  focusManager.setFocused(undefined)
  vi.unstubAllGlobals()
})

describe('Notification inbox and navbar', () => {
  it('refreshes once after sign-in, synchronizes both navbar bells and links to related records', async () => {
    const api = fixture()
    renderApp(ROOT)
    expect(await screen.findByText('Food budget has reached 80% of its limit.')).toBeInTheDocument()
    await waitForBadge(2)
    expect(api.sent('POST', ROOT + '/refresh')).toHaveLength(1)
    expect(api.sent('POST', ROOT + '/refresh')[0]?.headers['X-CSRF-TOKEN']).toBe('test-token')
    expect(screen.getByRole('link', { name: 'View budgets' })).toHaveAttribute('href', '/budgets?month=2026-12')
    expect(screen.getByRole('link', { name: 'View debt' })).toHaveAttribute('href', '/debts/d1')
    expect(screen.getByRole('link', { name: 'View savings goal' })).toHaveAttribute('href', '/savings-goals/g1')
    expect(api.sent('POST', '/transactions')).toHaveLength(0)
  })

  it('does not run the poller for a signed-out visitor', async () => {
    const api = fixture([], (call) => call.path === '/auth/me' ? json({}, 401) : undefined)
    renderApp(ROOT)
    await screen.findByRole('button', { name: 'Sign in' })
    expect(api.sent('POST', ROOT + '/refresh')).toHaveLength(0)
    expect(api.sent('GET', ROOT)).toHaveLength(0)
  })

  it('marks a notification read, filters the inbox and marks all unread items read', async () => {
    const api = fixture()
    const user = userEvent.setup()
    renderApp(ROOT)
    await waitForBadge(2)
    await user.click(await screen.findByRole('button', { name: 'Mark Budget warning as read' }))
    await waitForBadge(1)
    expect(api.sent('POST', ROOT + '/n1/read')[0]?.headers['X-CSRF-TOKEN']).toBe('test-token')
    expect(screen.getByRole('button', { name: 'Budget warning, read' })).toBeDisabled()
    await user.click(screen.getByRole('button', { name: 'Unread (1)' }))
    await waitFor(() => expect(screen.queryByText('Food budget has reached 80% of its limit.')).not.toBeInTheDocument())
    expect(await screen.findByText(debt.message)).toBeInTheDocument()
    expect(screen.queryByText(goal.message)).not.toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Mark all as read' }))
    expect(await screen.findByText('No unread notifications')).toBeInTheDocument()
    await waitForBadge(0)
    expect(api.sent('POST', ROOT + '/read-all')).toHaveLength(1)
    await user.click(screen.getByRole('button', { name: 'All' }))
    expect(await screen.findByText(goal.message)).toBeInTheDocument()
  })

  it('paginates the server results and returns to a valid page after read-all on unread page 2', async () => {
    const api = fixture(Array.from({ length: 21 }, (_, i) => item({ id: `n${i}`, title: `Alert ${i + 1}` })))
    const user = userEvent.setup()
    renderApp(ROOT + '?filter=unread')
    expect(await screen.findByText('1–20 of 21')).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Next' }))
    expect(await screen.findByRole('heading', { name: 'Alert 21' })).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Alert 1' })).not.toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Mark all as read' }))
    await waitFor(() => expect(api.sent('GET', ROOT).filter((c) => c.query.unreadOnly === 'true' && c.query.pageSize === '20').at(-1)?.query.page).toBe('1'))
    expect(await screen.findByText('No unread notifications')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Next' })).not.toBeInTheDocument()
  })

  it('refreshes on refocus without opening the inbox and reflects newly arrived alerts', async () => {
    const api = fixture([])
    renderApp('/accounts')
    await waitForBadge(0)
    await waitFor(() => expect(api.sent('POST', ROOT + '/refresh')).toHaveLength(1))
    api.add(debt)
    act(() => { focusManager.setFocused(false); focusManager.setFocused(true) })
    await waitForBadge(1)
    expect(api.sent('POST', ROOT + '/refresh')).toHaveLength(2)
  })

  it('keeps the history visible if refresh fails and retries manually', async () => {
    let fail = true
    const api = fixture([debt], (call) => call.path === `${ROOT}/refresh` && fail ? json({}, 500) : undefined)
    renderApp(ROOT)
    expect(await screen.findByText(debt.message)).toBeInTheDocument()
    expect(await screen.findByText('Could not check for new notifications. Use Refresh to try again.')).toBeInTheDocument()
    fail = false
    api.add(item())
    await userEvent.setup().click(screen.getByRole('button', { name: 'Refresh' }))
    expect(await screen.findByText(item().message)).toBeInTheDocument()
    await waitForBadge(2)
    expect(screen.queryByText('Could not check for new notifications. Use Refresh to try again.')).not.toBeInTheDocument()
  })

  it('keeps the unread notification if marking it read fails', async () => {
    const api = fixture([debt], (call) => call.path === ROOT + '/n2/read' ? json({}, 503) : undefined)
    renderApp(ROOT)
    await waitForBadge(1)
    const action = await screen.findByRole('button', { name: 'Mark Debt repayment overdue as read' })
    await userEvent.setup().click(action)
    await waitFor(() => expect(api.sent('POST', ROOT + '/n2/read')).toHaveLength(1))
    await waitFor(() => expect(action).toBeEnabled())
    await waitForBadge(1)
    expect(screen.getByText(debt.message)).toBeInTheDocument()
  })

  it('shows an empty history and handles a failed list with a retry', async () => {
    let fail = true
    fixture([], (call) => call.method === 'GET' && call.path === ROOT && fail ? json({}, 503) : undefined)
    renderApp(ROOT)
    const retry = await screen.findByRole('button', { name: 'Try again' })
    fail = false
    await userEvent.setup().click(retry)
    expect(await screen.findByText('No notifications yet')).toBeInTheDocument()
  })
})

describe('Notification preferences', () => {
  it('loads the actual settings, sends the entire profile and refreshes after save', async () => {
    const api = fixture()
    const user = userEvent.setup()
    renderApp(ROOT + '/preferences')
    const threshold = await screen.findByRole('spinbutton', { name: 'Warning threshold (%)' })
    expect(threshold).toHaveValue(80)
    expect(screen.getByRole('spinbutton', { name: 'Days before repayment' })).toHaveValue(0)
    const save = screen.getByRole('button', { name: 'Save preferences' })
    expect(save).toBeDisabled()
    await user.clear(threshold)
    await user.type(threshold, '75')
    await user.click(screen.getByRole('checkbox', { name: 'Budget limit reached' }))
    await user.click(save)
    await waitFor(() => expect(api.sent('PUT', PREFERENCES)).toHaveLength(1))
    expect(api.sent('PUT', PREFERENCES)[0]?.body).toEqual({ ...initialSettings, budgetWarningPercent: 75, budgetLimitEnabled: false })
    expect(api.sent('PUT', PREFERENCES)[0]?.headers['X-CSRF-TOKEN']).toBe('test-token')
    await waitFor(() => expect(save).toBeDisabled())
    await waitFor(() => expect(api.sent('POST', ROOT + '/refresh').length).toBeGreaterThanOrEqual(2))
    await user.click(screen.getByRole('link', { name: 'Notifications' }))
    await user.click(await screen.findByRole('link', { name: 'Preferences' }))
    expect(await screen.findByRole('spinbutton', { name: 'Warning threshold (%)' })).toHaveValue(75)
    expect(screen.getByRole('checkbox', { name: 'Budget limit reached' })).not.toBeChecked()
  })

  it('validates numeric ranges and allows discarding changes without a write', async () => {
    const api = fixture()
    const user = userEvent.setup()
    renderApp(ROOT + '/preferences')
    const milestone = await screen.findByRole('spinbutton', { name: 'Milestone threshold (%)' })
    await user.clear(milestone)
    await user.type(milestone, '100')
    await user.click(screen.getByRole('button', { name: 'Save preferences' }))
    expect(await screen.findByText('Enter a whole number from 1 to 99.')).toBeInTheDocument()
    expect(api.sent('PUT', PREFERENCES)).toHaveLength(0)
    await user.click(screen.getByRole('button', { name: 'Discard changes' }))
    expect(milestone).toHaveValue(50)
    expect(screen.getByRole('button', { name: 'Save preferences' })).toBeDisabled()
  })

  it('preserves a failed save and maps server field validation to the form', async () => {
    const api = fixture([], (call) => call.method === 'PUT' && call.path === PREFERENCES ? json({ errors: { BudgetWarningPercent: ['Threshold refused.'] } }, 400) : undefined)
    const user = userEvent.setup()
    renderApp(ROOT + '/preferences')
    const threshold = await screen.findByRole('spinbutton', { name: 'Warning threshold (%)' })
    await user.clear(threshold)
    await user.type(threshold, '70')
    await user.click(screen.getByRole('button', { name: 'Save preferences' }))
    expect(await screen.findByText('Threshold refused.')).toBeInTheDocument()
    expect(threshold).toHaveValue(70)
    expect(threshold).toHaveAttribute('aria-invalid', 'true')
    expect(api.sent('PUT', PREFERENCES)).toHaveLength(1)
  })
})
