import { useCallback, useEffect, useRef, useState } from 'react'
import { useMutation, useQueries } from '@tanstack/react-query'
import { financeApi, type ReportJob, type ReportFormat } from '../../api'

const reportIdsKey = 'contas-local:report-job-ids'
const downloadedIdsKey = 'contas-local:downloaded-report-ids'

function readIds(key: string) {
  try {
    const parsed: unknown = JSON.parse(localStorage.getItem(key) ?? '[]')
    return Array.isArray(parsed) ? parsed.filter((value): value is string => typeof value === 'string') : []
  } catch {
    return []
  }
}

function triggerDownload(blob: Blob, fileName: string) {
  const url = URL.createObjectURL(blob)
  const anchor = document.createElement('a')
  anchor.href = url
  anchor.download = fileName
  anchor.style.display = 'none'
  document.body.append(anchor)
  anchor.click()
  anchor.remove()
  window.setTimeout(() => URL.revokeObjectURL(url), 30_000)
}

export function useReportExports() {
  const [jobIds, setJobIds] = useState<string[]>(readIds(reportIdsKey))
  const [downloadedIds, setDownloadedIds] = useState<string[]>(readIds(downloadedIdsKey))
  const [downloadError, setDownloadError] = useState<string | null>(null)
  const downloadingIds = useRef(new Set<string>())
  const autoDownloadAttempts = useRef(new Set<string>())

  useEffect(() => localStorage.setItem(reportIdsKey, JSON.stringify(jobIds)), [jobIds])
  useEffect(() => localStorage.setItem(downloadedIdsKey, JSON.stringify(downloadedIds)), [downloadedIds])

  const reportQueries = useQueries({
    queries: jobIds.map((id) => ({
      queryKey: ['report-job', id],
      queryFn: ({ signal }) => financeApi.reportJob(id, signal),
      refetchInterval: (query: { state: { data?: ReportJob } }) => {
        const status = query.state.data?.status
        return status === 'Pending' || status === 'Processing' ? 1_500 : false
      },
    })),
  })

  const createMutation = useMutation({
    mutationFn: ({ month, format, institutionBank }: { month: string; format: ReportFormat; institutionBank: string | null }) => financeApi.createReport(month, format, institutionBank),
    onSuccess: (job) => setJobIds((current) => [job.id, ...current.filter((id) => id !== job.id)]),
  })

  const jobs = reportQueries.flatMap((query, index) => query.data ? [{ ...query.data, downloaded: downloadedIds.includes(jobIds[index]) }] : [])

  const download = useCallback(async (id: string) => {
    if (downloadingIds.current.has(id)) return
    downloadingIds.current.add(id)
    setDownloadError(null)
    try {
      const file = await financeApi.downloadReport(id)
      triggerDownload(file.blob, file.fileName)
      setDownloadedIds((current) => current.includes(id) ? current : [...current, id])
    } catch (error) {
      setDownloadError(error instanceof Error ? error.message : 'Não foi possível baixar o relatório.')
    } finally {
      downloadingIds.current.delete(id)
    }
  }, [])

  useEffect(() => {
    for (const job of jobs) {
      if (job.status === 'Succeeded' && !job.downloaded && !autoDownloadAttempts.current.has(job.id)) {
        autoDownloadAttempts.current.add(job.id)
        void download(job.id)
      }
    }
  }, [jobs, downloadedIds, download])

  return {
    jobs,
    createReport: (month: string, format: ReportFormat, institutionBank: string | null) => createMutation.mutate({ month, format, institutionBank }),
    isCreating: createMutation.isPending,
    createError: createMutation.isError ? createMutation.error.message : null,
    downloadError,
    download,
  }
}
