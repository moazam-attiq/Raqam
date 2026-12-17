import { useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useNavigate } from 'react-router'
import { Upload } from 'lucide-react'
import { PageHeader } from '@/components/layout/PageHeader'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { Card, CardBody, CardHeader } from '@/components/ui/Card'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { FormField } from '@/components/ui/FormField'
import { Select } from '@/components/ui/Select'
import { Spinner } from '@/components/ui/Spinner'
import { Table, Td, Th } from '@/components/ui/Table'
import { useAccounts } from '@/features/accounts/accounts-api'
import { formatTimestamp } from '@/lib/dates'
import { errorMessage } from '@/lib/api/errors'
import { importStatusLabels } from './import-display'
import { useImports, useImportOptions, useUploadImport } from './imports-api'

export function ImportsPage() {
  const accounts = useAccounts(true)
  const options = useImportOptions()
  const history = useImports()
  const upload = useUploadImport()
  const navigate = useNavigate()
  const [accountId, setAccountId] = useState('')
  const [file, setFile] = useState<File | null>(null)
  const [fileError, setFileError] = useState('')
  const available = (accounts.data ?? []).filter((account) => !account.isArchived)

  function submit(event: FormEvent) {
    event.preventDefault()
    if (!file || !options.data || !available.some((account) => account.id === accountId) || upload.isPending) return
    if (file.size === 0 || file.size > options.data.maxFileBytes) {
      setFileError(file.size === 0 ? 'Choose a non-empty CSV file.' : 'The file exceeds the upload size limit.')
      return
    }
    setFileError('')
    upload.mutate({ accountId, file }, { onSuccess: (batch) => navigate(`/imports/${batch.id}`) })
  }

  return (
    <>
      <PageHeader title="Imports" description="Import income and expenses from a bank statement CSV." />
      <Card className="mb-6">
        <CardHeader><h2 className="font-semibold">Upload statement</h2></CardHeader>
        <CardBody>
          {accounts.isError ? <ErrorState error={accounts.error} onRetry={() => void accounts.refetch()} />
            : options.isError ? <ErrorState error={options.error} onRetry={() => void options.refetch()} />
            : accounts.isPending || options.isPending ? <Spinner />
            : available.length === 0 ? <EmptyState title="No active accounts" description="Create an account before importing a statement." action={<Link to="/accounts" className="text-sm font-medium text-brand underline">Manage accounts</Link>} />
            : (
              <form onSubmit={submit} className="space-y-4">
                <div className="grid gap-4 sm:grid-cols-2">
                  <FormField label="Account">
                    {(field) => <Select {...field} required disabled={upload.isPending} value={accountId} onChange={(event) => setAccountId(event.target.value)}>
                      <option value="">Choose an account</option>
                      {available.map((account) => <option key={account.id} value={account.id}>{account.name}</option>)}
                    </Select>}
                  </FormField>
                  <FormField label="CSV file" error={fileError || undefined} hint={`UTF-8 CSV, up to ${options.data.maxFileBytes / 1024 / 1024} MB and ${options.data.maxRows.toLocaleString()} data rows.`}>
                    {(field) => <input {...field} type="file" accept=".csv,text/csv" aria-required="true" disabled={upload.isPending} className="block min-w-0 w-full rounded-lg border border-line bg-surface p-2 text-sm file:mr-2 file:rounded file:border-0 file:bg-sunken file:px-2 file:py-1 file:text-fg" onChange={(event) => { setFile(event.target.files?.[0] ?? null); setFileError(''); upload.reset() }} />}
                  </FormField>
                </div>
                <p className="text-sm text-muted">Nothing is added to your ledger until you review and confirm. Enter transfers separately.</p>
                {upload.isError && <p role="alert" className="text-sm text-danger">{errorMessage(upload.error)}</p>}
                <Button type="submit" loading={upload.isPending} disabled={!file || !accountId}><Upload aria-hidden="true" /> Upload and map columns</Button>
              </form>
            )}
        </CardBody>
      </Card>
      <Card>
        <CardHeader><h2 className="font-semibold">Import history</h2></CardHeader>
        {history.isPending ? <CardBody><Spinner /></CardBody>
          : history.isError ? <ErrorState error={history.error} onRetry={() => void history.refetch()} />
          : history.data.length === 0 ? <EmptyState title="No imports yet" description="Uploaded statements and their results will appear here." />
          : (
            <Table aria-label="Import history">
              <thead><tr><Th>Statement</Th><Th>Account</Th><Th>Status</Th><Th>Results</Th><Th><span className="sr-only">Action</span></Th></tr></thead>
              <tbody>{history.data.map((batch) => (
                <tr key={batch.id}>
                  <Td className="min-w-40 max-w-56 break-all"><p className="font-medium">{batch.originalFileName}</p><p className="mt-1 text-xs text-muted">{formatTimestamp(batch.createdAtUtc)}</p></Td>
                  <Td>{accounts.data?.find((account) => account.id === batch.accountId)?.name ?? 'Account unavailable'}</Td>
                  <Td><Badge tone={batch.status === 'Confirmed' ? 'income' : batch.status === 'Cancelled' ? 'neutral' : 'warning'}>{importStatusLabels[batch.status]}</Badge></Td>
                  <Td className="whitespace-nowrap text-xs">{batch.importedRows} imported · {batch.invalidRows} invalid<br />{batch.duplicateRows} possible duplicates</Td>
                  <Td><Link to={`/imports/${batch.id}`} className="font-medium text-brand underline" aria-label={`${batch.status === 'Uploaded' || batch.status === 'Previewed' ? 'Resume' : 'View'} ${batch.originalFileName}`}>{batch.status === 'Uploaded' || batch.status === 'Previewed' ? 'Resume' : 'View'}</Link></Td>
                </tr>
              ))}</tbody>
            </Table>
          )}
      </Card>
    </>
  )
}
