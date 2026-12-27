import { useState } from 'react'
import { useMutation } from '@tanstack/react-query'
import { Download } from 'lucide-react'
import { Button } from '@/components/ui/Button'
import { Select } from '@/components/ui/Select'
import { useToast } from '@/components/ui/toast-context'
import { api } from '@/lib/api/client'
import { errorMessage } from '@/lib/api/errors'
import type { ExportRequest } from './reports-api'

const formats = {
  csv: { label: 'CSV', mediaType: 'text/csv' },
  xlsx: { label: 'Excel', mediaType: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' },
  pdf: { label: 'PDF', mediaType: 'application/pdf' },
} as const
type Format = keyof typeof formats

/** Select a supported file format; only successful matching responses become downloaded files. */
export function ExportDownloadButton({ request, disabled }: { request: ExportRequest; disabled?: boolean }) {
  const { notify } = useToast()
  const [format, setFormat] = useState<Format>('csv')
  const download = useMutation({
    retry: false,
    mutationFn: async ({ path, query, filenameBase, selectedFormat }: ExportRequest & { selectedFormat: Format }) => {
      const { label, mediaType } = formats[selectedFormat]
      const blob = await api.downloadFile(path, { ...query, format: selectedFormat }, mediaType, label)
      const url = URL.createObjectURL(blob)
      const anchor = document.createElement('a')
      anchor.href = url
      anchor.download = filenameBase + '.' + selectedFormat
      document.body.append(anchor)
      try {
        anchor.click()
      } finally {
        anchor.remove()
        // Allow the browser to start reading the Blob before releasing it.
        setTimeout(() => URL.revokeObjectURL(url), 1000)
      }
      return label
    },
    onSuccess: (label) => notify(`${label} download started`, 'success'),
    onError: (error) => notify(errorMessage(error), 'error'),
  })
  return (
    <div className="flex flex-wrap items-center justify-end gap-2">
      <Select aria-label="Export format" value={format} disabled={disabled || download.isPending} onChange={(event) => setFormat(event.target.value as Format)}>
        {Object.entries(formats).map(([key, { label }]) => <option key={key} value={key}>{label}</option>)}
      </Select>
      <Button variant="secondary" loading={download.isPending} disabled={disabled} onClick={() => download.mutate({ ...request, selectedFormat: format })}>
        <Download /> Download {formats[format].label}
      </Button>
    </div>
  )
}
