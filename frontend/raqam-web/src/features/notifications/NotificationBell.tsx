import { Bell } from 'lucide-react'
import { NavLink } from 'react-router'
import { cn } from '@/lib/cn'

export function NotificationBell({ unreadCount, unavailable, variant = 'plain', onNavigate }: {
  unreadCount?: number
  unavailable: boolean
  variant?: 'plain' | 'side'
  onNavigate?: () => void
}) {
  const side = variant === 'side'
  const label = unreadCount === undefined
    ? unavailable ? 'Notifications, unread count unavailable' : 'Notifications'
    : `Notifications, ${unreadCount} unread${unavailable ? ', refresh unavailable' : ''}`
  return (
    <NavLink
      to="/notifications"
      aria-label={label}
      title={label}
      onClick={onNavigate}
      className={({ isActive }) => cn(
        'relative inline-flex size-9 shrink-0 items-center justify-center rounded-lg transition-colors',
        side ? 'text-side-fg hover:bg-side-hover focus-visible:outline-side-fg' : 'text-muted hover:bg-sunken hover:text-fg',
        isActive && (side ? 'bg-side-active' : 'bg-brand-soft text-brand-soft-fg'),
      )}
    >
      <Bell className="size-5" aria-hidden="true" />
      {unreadCount !== undefined && unreadCount > 0 && (
        <span aria-hidden="true" className="absolute -right-1 -top-1 flex min-w-4.5 items-center justify-center rounded-full bg-expense px-1 text-[10px] font-semibold leading-4.5 text-surface">
          {unreadCount > 99 ? '99+' : unreadCount}
        </span>
      )}
      {unavailable && unreadCount === undefined && <span aria-hidden="true" className="absolute right-0 top-0 size-2 rounded-full bg-gold" />}
    </NavLink>
  )
}
