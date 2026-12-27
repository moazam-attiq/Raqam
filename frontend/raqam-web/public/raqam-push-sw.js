/* Push only: never cache or intercept requests containing financial information. */
self.addEventListener('install', (event) => event.waitUntil(self.skipWaiting()))
self.addEventListener('activate', (event) => event.waitUntil(self.clients.claim()))
self.addEventListener('push', (event) => {
  let id
  try { id = event.data?.json()?.id } catch { /* generic notification on malformed data */ }
  const tag = typeof id === 'string' && /^[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}$/i.test(id) ? 'raqam-' + id : 'raqam-alert'
  event.waitUntil(self.registration.showNotification('Raqam', {
    body: 'You have a new notification. Open Raqam to view it.',
    icon: '/favicon.svg',
    tag,
    renotify: false,
  }))
})
self.addEventListener('notificationclick', (event) => {
  event.notification.close()
  event.waitUntil((async () => {
    const target = new URL('/notifications', self.location.origin).href
    const windows = await self.clients.matchAll({ type: 'window', includeUncontrolled: true })
    const existing = windows.find((client) => client.url === target)
    if (existing) return existing.focus()
    // Do not navigate another tab away from an unsaved financial form.
    return self.clients.openWindow(target)
  })())
})
