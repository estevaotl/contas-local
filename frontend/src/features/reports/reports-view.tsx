import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { AlertCircle, Check, Clock3, Download, FileDown, LoaderCircle } from 'lucide-react'
import { financeApi, type ReportFormat, type ReportJob } from '../../api'
import { Button } from '../../components/ui/Button'
import { Select } from '../../components/ui/Select'
import { currentMonth, monthLabel } from '../../shared/dates'
import './reports-view.css'

type ReportListItem = ReportJob & { downloaded: boolean }

export function ReportsView({
  jobs,
  isCreating,
  createError,
  downloadError,
  onCreate,
  onDownload,
}: {
  jobs: ReportListItem[]
  isCreating: boolean
  createError: string | null
  downloadError: string | null
  onCreate: (month: string, format: ReportFormat, institutionBank: string | null) => void
  onDownload: (id: string) => void
}) {
  const [month, setMonth] = useState(currentMonth)
  const [format, setFormat] = useState<ReportFormat>('xlsx')
  const [institutionBank, setInstitutionBank] = useState('')
  const institutionsQuery = useQuery({
    queryKey: ['institutions'],
    queryFn: ({ signal }) => financeApi.institutions(signal),
    staleTime: 30_000,
  })
  const institutionBanks = [...new Set((institutionsQuery.data ?? []).map((institution) => institution.bank))]
    .sort((left, right) => left.localeCompare(right, 'pt-BR'))
  const activeJobs = jobs.filter((job) => job.status === 'Pending' || job.status === 'Processing').length

  return (
    <div className="reports-page">
      <section className="reports-intro">
        <div className="reports-intro-icon"><FileDown size={21} /></div>
        <div><h2>Exporte seus lançamentos</h2><p>O relatório inclui os lançamentos de cartão do mês, com instituição, categoria e valor. Você pode continuar usando o app enquanto ele é gerado.</p></div>
      </section>

      <section className="reports-form-card">
        <div className="reports-form-heading"><div><h2>Novo relatório</h2><p>Escolha o período e o formato do arquivo.</p></div></div>
        <form className="reports-form" onSubmit={(event) => { event.preventDefault(); onCreate(month, format, institutionBank || null) }}>
          <label><span>Mês da fatura</span><input type="month" value={month} onChange={(event) => setMonth(event.currentTarget.value)} required /></label>
          <label><span>Formato</span><Select
            aria-label="Formato do relatório"
            value={format}
            onValueChange={(value) => setFormat(value as ReportFormat)}
            options={[
              { value: 'xlsx', label: 'Excel moderno (.xlsx)' },
              { value: 'xls', label: 'Excel 97–2003 (.xls)' },
              { value: 'csv', label: 'CSV (.csv)' },
              { value: 'pdf', label: 'PDF (.pdf)' },
            ]}
          /></label>
          <label><span>Instituição</span><Select
            aria-label="Instituição do relatório"
            value={institutionBank}
            onValueChange={setInstitutionBank}
            options={[
              { value: '', label: 'Todas as instituições' },
              ...institutionBanks.map((bank) => ({ value: bank, label: bank })),
            ]}
          /></label>
          <Button type="submit" disabled={isCreating || !month}>
            {isCreating ? <LoaderCircle size={16} className="spin" /> : <FileDown size={16} />}
            {isCreating ? 'Enviando para a fila' : 'Gerar relatório'}
          </Button>
        </form>
        {createError && <div className="reports-message reports-message-error" role="alert"><AlertCircle size={16} />{createError}</div>}
        {downloadError && <div className="reports-message reports-message-error" role="alert"><AlertCircle size={16} />{downloadError}</div>}
        <div className="reports-queue-note"><Clock3 size={15} />{activeJobs > 0 ? `${activeJobs} ${activeJobs === 1 ? 'relatório está' : 'relatórios estão'} na fila ou em processamento.` : 'O download começa automaticamente assim que a geração terminar.'}</div>
      </section>

      <section className="reports-history-card">
        <div className="reports-form-heading"><div><h2>Relatórios recentes</h2><p>Pedidos enviados neste navegador.</p></div></div>
        {jobs.length === 0 ? <div className="reports-empty">Seus relatórios gerados aparecerão aqui.</div> : (
          <div className="reports-job-list">
            {jobs.map((job) => {
              const statusLabel = job.status === 'Pending' ? 'Na fila' : job.status === 'Processing' ? 'Gerando arquivo' : job.status === 'Succeeded' ? (job.downloaded ? 'Download iniciado' : 'Pronto para baixar') : 'Falhou'
              return (
                <article className={`reports-job reports-job-${job.status.toLowerCase()}`} key={job.id}>
                  <span className="reports-job-icon">{job.status === 'Succeeded' ? <Check size={17} /> : job.status === 'Failed' ? <AlertCircle size={17} /> : job.status === 'Processing' ? <LoaderCircle size={17} className="spin" /> : <Clock3 size={17} />}</span>
                  <div className="reports-job-copy"><strong>{monthLabel(job.month)} · {job.format.toUpperCase()} · {job.institutionBank ?? 'Todas as instituições'}</strong><span>{job.status === 'Failed' ? job.lastError ?? statusLabel : statusLabel}</span></div>
                  {job.status === 'Succeeded' && <Button variant="quiet" onClick={() => onDownload(job.id)}><Download size={15} />Baixar novamente</Button>}
                  {job.status === 'Failed' && <Button variant="quiet" disabled={isCreating} onClick={() => onCreate(job.month, job.format, job.institutionBank)}>Tentar novamente</Button>}
                </article>
              )
            })}
          </div>
        )}
      </section>
    </div>
  )
}
