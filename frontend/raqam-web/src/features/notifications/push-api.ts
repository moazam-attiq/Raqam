import { api } from '@/lib/api/client'
import { isApiError } from '@/lib/api/errors'

export interface PushConfiguration {
  enabled: boolean
  workerEnabled: boolean
  publicKey: string | null
}

export function supportsPush() {
  return window.isSecureContext && 'serviceWorker' in navigator && 'PushManager' in window && 'Notification' in window
}

export function decodeApplicationServerKey(value: string): Uint8Array<ArrayBuffer> {
  const decoded = atob(value.replace(/-/g, '+').replace(/_/g, '/').padEnd(Math.ceil(value.length / 4) * 4, '='))
  const result = Uint8Array.from(decoded, (char) => char.charCodeAt(0))
  if (result.length !== 65 || result[0] !== 4) throw new Error('Invalid server push key.')
  return result
}

export async function currentSubscription() {
  if (!supportsPush()) return null
  const registration = await navigator.serviceWorker.getRegistration('/')
  return await registration?.pushManager.getSubscription() ?? null
}

export const pushApi = {
  configuration: () => api.get<PushConfiguration>('/push/configuration'),
  status: (endpoint: string) => api.post<{ registered: boolean }>('/push/status', { endpoint }),
  subscribe: (subscription: PushSubscription) => api.post<{ registered: boolean }>('/push/subscribe', subscription.toJSON()),
  unsubscribe: (endpoint: string, signal?: AbortSignal) => api.post<void>('/push/unsubscribe', { endpoint }, { signal }),
}

export async function enablePush(publicKey: string) {
  if (!supportsPush()) throw new Error('This browser does not support Web Push in this context.')
  // Permission request must be directly initiated by the user, especially on mobile Safari.
  const permission = await Notification.requestPermission()
  if (permission !== 'granted') throw new Error('Notification permission was not granted. You can change it in your browser settings.')
  await navigator.serviceWorker.register('/raqam-push-sw.js', { scope: '/' })
  const registration = await navigator.serviceWorker.ready
  let subscription = await registration.pushManager.getSubscription()
  // A subscription is tied to the VAPID public key. Replace it after a deliberate rotation.
  const key = decodeApplicationServerKey(publicKey)
  if (subscription) {
    const previous = subscription.options.applicationServerKey
    if (!previous || new Uint8Array(previous).length !== key.length || new Uint8Array(previous).some((v, i) => v !== key[i])) {
      await pushApi.unsubscribe(subscription.endpoint)
      await subscription.unsubscribe()
      subscription = null
    }
  }
  const created = !subscription
  subscription ??= await registration.pushManager.subscribe({ userVisibleOnly: true, applicationServerKey: key })
  try {
    await pushApi.subscribe(subscription)
  } catch (error) {
    // Do not transfer a shared browser's subscription between users.
    if (created || (isApiError(error) && error.status === 409)) await subscription.unsubscribe().catch(() => false)
    throw error
  }
}

export async function disablePush() {
  const subscription = await currentSubscription()
  if (!subscription) return
  // Revoke locally even if the server cannot be reached. Expired endpoints are removed by the worker.
  try { await subscription.unsubscribe() }
  finally { await pushApi.unsubscribe(subscription.endpoint) }
}

export async function revokePushOnSignOut() {
  try {
    const subscription = await currentSubscription()
    if (!subscription) return
    await subscription.unsubscribe()
    const controller = new AbortController()
    const timer = setTimeout(() => controller.abort(), 2000)
    try {
      await Promise.race([
        pushApi.unsubscribe(subscription.endpoint, controller.signal),
        new Promise<void>((resolve) => controller.signal.addEventListener('abort', () => resolve(), { once: true })),
      ])
    } finally { clearTimeout(timer) }
  } catch { /* never block signing out on push cleanup */ }
}
