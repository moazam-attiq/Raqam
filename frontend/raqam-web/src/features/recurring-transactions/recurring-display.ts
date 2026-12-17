import type { BlockedReason, RecurringSchedule } from './recurring-api'

/** The API's due clock uses PKT, even when the browser is travelling. */
export function pakistanToday(now = new Date()): string {
  const parts = new Intl.DateTimeFormat('en-CA', {
    timeZone: 'Asia/Karachi', year: 'numeric', month: '2-digit', day: '2-digit',
  }).formatToParts(now)
  return ['year', 'month', 'day'].map((part) => parts.find((item) => item.type === part)?.value ?? '').join('-')
}

export function isOpen(schedule: RecurringSchedule) {
  return schedule.status === 'Active' || schedule.status === 'Paused'
}

export function requiresAttention(schedule: RecurringSchedule) {
  return schedule.status === 'Active' && (schedule.needsReview || Boolean(schedule.blockedReason))
}

export function canResolve(schedule: RecurringSchedule) {
  return schedule.status === 'Active' && Boolean(schedule.nextOccurrenceDate) && (schedule.needsReview || schedule.dueToday)
}

export const blockedMessages: Record<BlockedReason, string> = {
  AccountUnavailable: 'The account is unavailable or archived. Edit the schedule to choose an active account.',
  CategoryUnavailable: 'The category is unavailable or archived. Edit the schedule to choose an active category.',
  CategoryMismatch: 'The category no longer matches the transaction type. Edit the schedule to choose a matching category.',
  InsufficientBalance: 'Not enough available balance. Add funds or edit the schedule before posting.',
}

export function recurrenceLabel(schedule: RecurringSchedule) {
  if (schedule.status !== 'Active') return schedule.status
  if (schedule.blockedReason) return 'Blocked'
  if (schedule.needsReview) return 'Missed'
  if (schedule.dueToday) return 'Due today'
  return 'Upcoming'
}

/** Never hide a missed date behind an upcoming one. Within each group use the oldest first. */
export function sortSchedules(schedules: RecurringSchedule[]) {
  const priority = (schedule: RecurringSchedule) => requiresAttention(schedule) ? 0
    : schedule.status === 'Active' ? 1 : schedule.status === 'Paused' ? 2 : 3
  return [...schedules].sort((a, b) => priority(a) - priority(b)
    || (a.nextOccurrenceDate ?? '9999-12-31').localeCompare(b.nextOccurrenceDate ?? '9999-12-31')
    || a.name.localeCompare(b.name))
}
