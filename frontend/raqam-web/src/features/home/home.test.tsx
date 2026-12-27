import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { json, mockApi } from '@/test/api-mock'
import { renderApp } from '@/test/render-app'
import { creator } from './creator-links'

afterEach(() => vi.unstubAllGlobals())

describe('Public project homepage', () => {
  it('renders the static overview even when the API is unavailable', () => {
    const api = mockApi(() => json({ title: 'Offline' }, 503))
    renderApp('/')
    expect(screen.getByRole('heading', { level: 1, name: /know where your money goes/i })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Accounts & transactions' })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: creator.name })).toBeInTheDocument()
    expect(screen.getByText(/illustrative figures only/i)).toBeInTheDocument()
    expect(screen.queryByRole('navigation', { name: 'Main' })).not.toBeInTheDocument()
    expect(api.calls).toHaveLength(0)
  })

  it('links to the project and creator profiles without exposing financial information', () => {
    const api = mockApi(() => json({ id: 'private-owner', email: 'private@example.com' }))
    renderApp('/')
    const links = within(screen.getByRole('list', { name: 'Creator contact links' }))
    const expected = [
      ['GitHub', 'https://github.com/moazam-attiq'],
      ['LinkedIn', 'https://www.linkedin.com/in/moazam-attiq'],
      ['Instagram', 'https://www.instagram.com/the_moazam14'],
      ['Facebook', 'https://www.facebook.com/the.moazam14'],
      ['WhatsApp', 'https://wa.link/kv82f1'],
      ['Email', 'mailto:Moazam498.mam@gmail.com'],
      ['Portfolio', 'https://moazam-portfolio.vercel.app'],
    ] as const
    expect(links.getAllByRole('link')).toHaveLength(expected.length)
    for (const [name, href] of expected) {
      const link = links.getByRole('link', { name })
      expect(link).toHaveAttribute('href', href)
      if (name !== 'Email') {
        expect(link).toHaveAttribute('target', '_blank')
        expect(link).toHaveAttribute('rel', 'noopener noreferrer')
      }
    }
    expect(screen.getByRole('link', { name: 'Project on GitHub' })).toHaveAttribute('href', creator.repository)
    expect(screen.queryByText('private@example.com')).not.toBeInTheDocument()
    expect(api.calls).toHaveLength(0)
  })

  it('requires sign-in to open the dashboard from the homepage', async () => {
    const api = mockApi((call) => call.path === '/auth/me' ? new Response(null, { status: 401 }) : undefined)
    const user = userEvent.setup()
    renderApp('/')
    const dashboard = screen.getAllByRole('link', { name: 'Open dashboard' })[0]!
    expect(dashboard).toHaveAttribute('href', '/dashboard')
    await user.click(dashboard)
    expect(await screen.findByRole('heading', { level: 1, name: 'Sign in' })).toBeInTheDocument()
    expect(api.sent('GET', '/auth/me')).toHaveLength(1)
    expect(api.calls.every((call) => call.path === '/auth/me')).toBe(true)
  })

  it('takes a signed-in visitor to the dashboard without another sign-in', async () => {
    mockApi((call) => call.path === '/auth/me' ? json({ id: '1', email: 'owner@example.com' }) : undefined)
    const user = userEvent.setup()
    renderApp('/')
    await user.click(screen.getAllByRole('link', { name: 'Open dashboard' })[0]!)
    expect(await screen.findByRole('heading', { level: 1, name: 'Dashboard' })).toBeInTheDocument()
    const nav = screen.getAllByRole('navigation', { name: 'Main' })[0]!
    expect(within(nav).getByRole('link', { name: 'Dashboard' })).toHaveAttribute('aria-current', 'page')
    await user.click(screen.getAllByRole('link', { name: 'Raqam home' })[0]!)
    expect(await screen.findByRole('heading', { level: 1, name: /know where your money goes/i })).toBeInTheDocument()
    expect(screen.queryByText('owner@example.com')).not.toBeInTheDocument()
  })

  it('allows the visitor to return home from sign-in', async () => {
    mockApi((call) => call.path === '/auth/me' ? new Response(null, { status: 401 }) : undefined)
    const user = userEvent.setup()
    renderApp('/sign-in')
    await user.click(await screen.findByRole('link', { name: 'Back to home' }))
    expect(await screen.findByRole('heading', { level: 1, name: /know where your money goes/i })).toBeInTheDocument()
  })
})

describe('Public not-found route', () => {
  it('shows the 404 without contacting the API and returns home', async () => {
    const api = mockApi(() => json({ title: 'Offline' }, 503))
    const user = userEvent.setup()
    renderApp('/not-a-page')
    expect(screen.getByRole('heading', { level: 1, name: 'Page not found' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Go to dashboard' })).toHaveAttribute('href', '/dashboard')
    expect(screen.queryByRole('navigation', { name: 'Main' })).not.toBeInTheDocument()
    await user.click(screen.getByRole('link', { name: 'Back to home' }))
    expect(screen.getByRole('heading', { level: 1, name: /know where your money goes/i })).toBeInTheDocument()
    expect(api.calls).toHaveLength(0)
  })

  it('protects the dashboard link on the 404 page', async () => {
    mockApi((call) => call.path === '/auth/me' ? new Response(null, { status: 401 }) : undefined)
    const user = userEvent.setup()
    renderApp('/dashboard/not-found')
    await user.click(screen.getByRole('link', { name: 'Go to dashboard' }))
    expect(await screen.findByRole('heading', { level: 1, name: 'Sign in' })).toBeInTheDocument()
  })
})
