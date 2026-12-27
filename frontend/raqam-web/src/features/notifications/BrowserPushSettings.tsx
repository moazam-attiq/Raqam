import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Card } from '@/components/ui/Card'
import { Button } from '@/components/ui/Button'
import { currentSubscription, disablePush, enablePush, pushApi, supportsPush } from './push-api'

export function BrowserPushSettings({ owner }: { owner: string }) {
  const supported = supportsPush()
  const config = useQuery({
    queryKey: ['push-configuration', owner],
    queryFn: pushApi.configuration,
    enabled: supported && !!owner,
    retry: false,
  })
  const status = useQuery({
    queryKey: ['push-device', owner],
    queryFn: async () => {
      const subscription = await currentSubscription()
      return subscription ? (await pushApi.status(subscription.endpoint)).registered : false
    },
    enabled: supported && !!owner,
    retry: false,
  })
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const active = status.data === true
  const ready = config.data?.enabled && config.data.workerEnabled && !!config.data.publicKey
  const denied = supported && Notification.permission === 'denied'

  async function change() {
    setBusy(true)
    setError('')
    try {
      if (active) await disablePush()
      else if (config.data?.publicKey) await enablePush(config.data.publicKey)
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Could not update browser notifications. Try again.')
    } finally {
      await status.refetch()
      setBusy(false)
    }
  }

  return (
    <Card className="mb-4 space-y-3 p-4 sm:p-5">
      <h2 className="text-base font-semibold text-fg">Browser notifications</h2>
      <p className="text-sm text-muted">Receive alerts on this device even when the portal tab is closed. Only a generic message appears on your lock screen; open Raqam to see the details. Signing out turns off notifications on this browser.</p>
      {!supported ? <p className="text-sm text-muted">Web Push is unavailable in this browser or context. On iPhone or iPad, open Raqam from an installed Home Screen web app.</p>
        : config.isError || status.isError ? <><p role="alert" className="text-sm text-danger">Could not check browser notifications.</p><Button variant="secondary" onClick={() => { void config.refetch(); void status.refetch() }}>Retry</Button></>
        : config.isPending || status.isPending ? <p role="status" className="text-sm text-muted">Checking this device…</p>
        : <>
            {!ready && <p className="text-sm text-muted">Background delivery is not enabled on the server.</p>}
            {denied && <p className="text-sm text-muted">Notification permission is blocked. Change it in browser settings to enable notifications.</p>}
            <p className="text-sm font-medium text-fg">{active ? 'Enabled on this device' : 'Not enabled on this device'}</p>
            <Button type="button" variant={active ? 'secondary' : 'primary'} loading={busy} disabled={busy || (!active && (!ready || denied))} onClick={() => void change()}>
              {active ? 'Disable on this device' : 'Enable on this device'}
            </Button>
          </>}
      {error && <p role="alert" className="text-sm text-danger">{error}</p>}
    </Card>
  )
}
