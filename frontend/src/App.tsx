import { useEffect, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  ArrowDownLeft,
  ArrowLeft,
  ArrowRight,
  ArrowUpRight,
  Banknote,
  CalendarDays,
  Check,
  ChevronDown,
  CircleHelp,
  Clock3,
  CreditCard,
  FileText,
  LayoutDashboard,
  LoaderCircle,
  LockKeyhole,
  RefreshCw,
  ShieldCheck,
  ShoppingCart,
  Sparkles,
  Wifi,
  WifiOff,
} from 'lucide-react'
import './App.css'
import { financeApi, type InstallmentPurchase, type Invoice, type SyncJob } from './api'

const formatCurrency = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' })
const formatLongMonth = new Intl.DateTimeFormat('pt-BR', { month: 'long', year: 'numeric' })
const formatDate = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: 'short' })
const formatTransactionTime = new Intl.DateTimeFormat('pt-BR', { hour: '2-digit', minute: '2-digit' })

function currentMonth() {
  const now = new Date()
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}`
}

function monthLabel(month: string) {
  const [year, index] = month.split('-').map(Number)
  return formatLongMonth.format(new Date(year, index - 1, 1))
}

function moveMonth(month: string, amount: number) {
  const [year, index] = month.split('-').map(Number)
  const date = new Date(year, index - 1 + amount, 1)
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}`
}

function initials(name: string) {
  return name.trim().split(/\s+/).slice(0, 2).map((part) => part[0]).join('').toUpperCase()
}

function providerLabel(value: string) {
  return value.replaceAll('_', ' ').toLocaleLowerCase('pt-BR').replace(/(^|\s)\p{L}/gu, (letter) => letter.toLocaleUpperCase('pt-BR'))
}

function isInstallment(line: Invoice['lines'][number]) {
  return line.paymentType?.toUpperCase() === 'INSTALLMENT' || (line.totalInstallments ?? 0) > 1
}

function estimatedRemainingAmount(line: Invoice['lines'][number]) {
  if (line.installmentNumber === null || line.totalInstallments === null) return null
  const remainingInstallments = Math.max(0, line.totalInstallments - line.installmentNumber)
  if (remainingInstallments === 0) return null
  if (line.installmentPurchaseTotalAmount !== null)
    return Math.max(0, Math.abs(line.installmentPurchaseTotalAmount) - Math.abs(line.amount) * line.installmentNumber)
  return Math.abs(line.amount) * remainingInstallments
}

function statusLabel(status: SyncJob['status']) {
  return {
    Pending: 'Na fila',
    Processing: 'Sincronizando',
    Succeeded: 'Concluída',
    Failed: 'Falhou',
  }[status]
}

export default function App() {
  const [month, setMonth] = useState(currentMonth)
  const [activePage, setActivePage] = useState<'invoices' | 'installments'>('invoices')
  const [jobId, setJobId] = useState<string | null>(null)
  const queryClient = useQueryClient()

  const invoiceQuery = useQuery({
    queryKey: ['invoices', month],
    queryFn: ({ signal }) => financeApi.invoices(month, signal),
  })

  const integrationQuery = useQuery({
    queryKey: ['pluggy-status'],
    queryFn: ({ signal }) => financeApi.pluggyStatus(signal),
    staleTime: 60_000,
  })

  const createSyncMutation = useMutation({
    mutationFn: () => financeApi.createSyncJob(crypto.randomUUID()),
    onSuccess: (job) => setJobId(job.id),
  })

  const syncQuery = useQuery({
    queryKey: ['sync-job', jobId],
    queryFn: ({ signal }) => financeApi.syncJob(jobId!, signal),
    enabled: jobId !== null,
    refetchInterval: (query) => {
      const status = query.state.data?.status
      return status === 'Pending' || status === 'Processing' ? 1_500 : false
    },
  })

  useEffect(() => {
    if (syncQuery.data?.status === 'Succeeded') {
      void queryClient.invalidateQueries({ queryKey: ['invoices'] })
      void queryClient.invalidateQueries({ queryKey: ['installment-purchases'] })
      void queryClient.invalidateQueries({ queryKey: ['pluggy-status'] })
    }
  }, [queryClient, syncQuery.data?.status])

  const invoices = invoiceQuery.data?.invoices ?? []
  const total = invoices.reduce((sum, invoice) => sum + invoice.totalAmount, 0)
  const categories = new Map<string, number>()
  for (const invoice of invoices) {
    for (const line of invoice.lines) {
      categories.set(line.category, (categories.get(line.category) ?? 0) + Math.abs(line.amount))
    }
  }
  const totals = {
    total,
    official: invoices.filter((invoice) => invoice.source === 'official').length,
    categories: [...categories.entries()].sort((left, right) => right[1] - left[1]).slice(0, 4),
  }

  const syncJob = syncQuery.data
  const isSyncing = createSyncMutation.isPending || syncJob?.status === 'Pending' || syncJob?.status === 'Processing'
  const pluggyStatus = integrationQuery.data
  const syncFinished = syncJob?.status === 'Succeeded' || syncJob?.status === 'Failed'

  return (
    <div className="app-shell">
      <aside className="sidebar" aria-label="Navegação principal">
        <a className="brand" href="#conteudo" aria-label="Contas Local, ir para o conteúdo">
          <span className="brand-mark"><span /></span>
          <span className="brand-copy"><strong>contas</strong><small>LOCAL</small></span>
        </a>

        <div className="sidebar-section-label">FINANÇAS</div>
        <nav className="main-nav">
          <a className="nav-link" href="#visao-geral" aria-label="Visão geral" aria-disabled="true" title="Em breve">
            <LayoutDashboard size={19} strokeWidth={1.8} /><span>Visão geral</span>
          </a>
          <a className={`nav-link ${activePage === 'invoices' ? 'active' : ''}`} href="#faturas" aria-label="Faturas" aria-current={activePage === 'invoices' ? 'page' : undefined} onClick={(event) => { event.preventDefault(); setActivePage('invoices') }}>
            <CreditCard size={19} strokeWidth={1.8} /><span>Faturas</span>{activePage === 'invoices' && <span className="nav-pip" />}
          </a>
          <a className={`nav-link ${activePage === 'installments' ? 'active' : ''}`} href="#compras-parceladas" aria-label="Compras parceladas" aria-current={activePage === 'installments' ? 'page' : undefined} onClick={(event) => { event.preventDefault(); setActivePage('installments') }}>
            <ShoppingCart size={19} strokeWidth={1.8} /><span>Compras parceladas</span>{activePage === 'installments' && <span className="nav-pip" />}
          </a>
        </nav>

        <div className="sidebar-divider" />
        <div className="sidebar-section-label">CONTA</div>
        <div className="nav-link account-nav" role="img" aria-label="Instituições"><Banknote size={19} strokeWidth={1.8} /><span>Instituições</span></div>

        <div className="sidebar-spacer" />
        <div className="privacy-card">
          <div className="privacy-icon"><LockKeyhole size={16} /></div>
          <strong>Seus dados ficam locais</strong>
          <span>Suas finanças são armazenadas no ambiente que você controla.</span>
        </div>
        <div className="profile-row">
          <div className="profile-avatar">EL</div>
          <div className="profile-copy"><strong>Meu espaço</strong><span>Conta pessoal</span></div>
          <ChevronDown size={16} className="profile-chevron" />
        </div>
      </aside>

      <main id="conteudo" className="main-content">
        <header className="topbar">
          <div className="breadcrumb"><span>Financeiro</span><span className="breadcrumb-slash">/</span><strong>{activePage === 'invoices' ? 'Faturas' : 'Compras parceladas'}</strong></div>
          <div className="topbar-right">
            <span className="local-badge"><span /> Ambiente local</span>
            <button className="icon-button help-button" aria-label="Ajuda" title="Ajuda"><CircleHelp size={18} /></button>
          </div>
        </header>

        <div className="page-wrap">
          <section className="page-heading">
            <div>
              <div className="eyebrow"><span className="eyebrow-line" /> SEU DINHEIRO, COM CLAREZA</div>
              <h1>{activePage === 'invoices' ? 'Faturas' : 'Compras parceladas'}</h1>
              <p>{activePage === 'invoices' ? 'Acompanhe seus cartões e entenda para onde vai cada real.' : 'Veja o andamento das compras e estime o que ainda falta pagar.'}</p>
            </div>
            <button
              className={`button button-primary ${isSyncing ? 'is-syncing' : ''}`}
              onClick={() => createSyncMutation.mutate()}
              disabled={isSyncing || !pluggyStatus?.configured}
              title={!pluggyStatus?.configured ? 'Configure uma conexão Pluggy para sincronizar' : undefined}
            >
              {isSyncing ? <LoaderCircle size={17} className="spin" /> : <RefreshCw size={16} />}
              {isSyncing ? 'Sincronizando' : 'Atualizar dados'}
            </button>
          </section>

          {activePage === 'invoices' && <>
          <section className="month-bar" aria-label="Selecionar mês da fatura">
            <div className="month-control">
              <button className="month-arrow" aria-label="Mês anterior" onClick={() => setMonth((value) => moveMonth(value, -1))}><ArrowLeft size={17} /></button>
              <div className="month-title"><CalendarDays size={17} /><span>{monthLabel(month)}</span></div>
              <button className="month-arrow" aria-label="Próximo mês" onClick={() => setMonth((value) => moveMonth(value, 1))}><ArrowRight size={17} /></button>
            </div>
            <div className="month-context"><span className="context-dot" /> Dados do período selecionado</div>
          </section>

          {invoiceQuery.isLoading && <DashboardSkeleton />}
          {invoiceQuery.isError && (
            <div className="error-panel" role="alert">
              <div className="error-icon"><WifiOff size={19} /></div>
              <div><strong>Não foi possível carregar as faturas</strong><p>{invoiceQuery.error.message}</p></div>
              <button className="button button-quiet" onClick={() => void invoiceQuery.refetch()}>Tentar novamente</button>
            </div>
          )}

          {!invoiceQuery.isLoading && !invoiceQuery.isError && (
            <>
              <section className="summary-grid" aria-label="Resumo das faturas">
                <article className="summary-card total-card">
                  <div className="summary-card-top"><span className="summary-label">TOTAL DAS FATURAS</span><span className="summary-icon lavender"><CreditCard size={17} /></span></div>
                  <div className="summary-number">{formatCurrency.format(totals.total)}</div>
                  <div className="summary-foot"><span className="summary-foot-icon"><ArrowDownLeft size={13} /></span>{invoiceQuery.data?.transactionCount ?? 0} lançamentos neste período</div>
                </article>
                <article className="summary-card cards-card">
                  <div className="summary-card-top"><span className="summary-label">CARTÕES COM FATURA</span><span className="summary-icon mint"><CreditCard size={17} /></span></div>
                  <div className="summary-number">{invoices.length}<small> {invoices.length === 1 ? 'cartão' : 'cartões'}</small></div>
                  <div className="summary-foot"><span className="summary-foot-icon mint-text"><Check size={13} /></span>{totals.official} com valor oficial da instituição</div>
                </article>
                <article className="summary-card sync-card">
                  <div className="summary-card-top"><span className="summary-label">CONEXÃO</span><span className={`summary-icon ${pluggyStatus?.configured ? 'mint' : 'sand'}`}>{pluggyStatus?.configured ? <Wifi size={17} /> : <WifiOff size={17} />}</span></div>
                  <div className="summary-number connection-number">{integrationQuery.isLoading ? 'Verificando' : pluggyStatus?.configured ? 'Conectada' : 'Pendente'}</div>
                  <div className="summary-foot">{pluggyStatus?.connections ?? 0} de {pluggyStatus?.maxConnections ?? 5} conexões configuradas</div>
                </article>
              </section>

              {createSyncMutation.isError && (
                <div className="sync-banner sync-failed" role="alert">
                  <WifiOff size={16} />
                  <span>{createSyncMutation.error.message}</span>
                  <button onClick={() => createSyncMutation.reset()} aria-label="Fechar mensagem">×</button>
                </div>
              )}

              {syncQuery.isError && (
                <div className="sync-banner sync-failed" role="alert">
                  <WifiOff size={16} />
                  <span>Não foi possível consultar o estado da sincronização.</span>
                  <button className="text-retry" onClick={() => void syncQuery.refetch()} aria-label="Tentar consultar novamente">Tentar novamente</button>
                </div>
              )}

              {syncJob && (
                <div className={`sync-banner ${syncJob.status === 'Failed' ? 'sync-failed' : syncJob.status === 'Succeeded' ? 'sync-success' : ''}`} role="status">
                  {syncJob.status === 'Succeeded' ? <Check size={16} /> : syncFinished ? <WifiOff size={16} /> : <LoaderCircle size={16} className="spin" />}
                  <span>{syncJob.status === 'Failed' ? syncJob.lastError ?? 'A sincronização falhou.' : `Sincronização ${statusLabel(syncJob.status).toLowerCase()}.`}</span>
                  {syncFinished && <button onClick={() => setJobId(null)} aria-label="Fechar mensagem">×</button>}
                </div>
              )}

              {invoiceQuery.data?.note && invoices.length > 0 && <div className="info-note"><Sparkles size={15} /><span>{invoiceQuery.data.note}</span></div>}

              <section className="content-grid">
                <div className="invoices-section">
                  <div className="section-heading">
                    <div><h2>Suas faturas</h2><p>Valores e lançamentos por cartão</p></div>
                    {invoices.length > 0 && <span className="result-count">{invoices.length} {invoices.length === 1 ? 'fatura' : 'faturas'}</span>}
                  </div>

                  {invoices.length === 0 ? (
                    <EmptyState month={month} configured={pluggyStatus?.configured ?? false} onSync={() => createSyncMutation.mutate()} syncing={isSyncing} />
                  ) : (
                    <div className="invoice-list">
                      {invoices.map((invoice) => <InvoiceCard key={invoice.accountId} invoice={invoice} />)}
                    </div>
                  )}
                </div>

                <aside className="insights-column" aria-label="Resumo por categoria e conexão">
                  <section className="insight-card category-card">
                    <div className="insight-heading"><div><h2>Por categoria</h2><p>Gastos registrados no mês</p></div><span className="small-chart-icon"><Sparkles size={16} /></span></div>
                    {totals.categories.length === 0 ? (
                      <div className="category-empty">As categorias aparecem quando houver lançamentos na fatura.</div>
                    ) : (
                      <div className="category-list">
                        {totals.categories.map(([category, value], index) => (
                          <div className="category-row" key={category}>
                            <div className="category-meta"><span className={`category-dot color-${index}`} /><span>{category}</span><strong>{formatCurrency.format(value)}</strong></div>
                            <div className="category-track"><span className={`category-fill color-${index}`} style={{ width: `${Math.max(8, (value / totals.categories[0][1]) * 100)}%` }} /></div>
                          </div>
                        ))}
                      </div>
                    )}
                    <div className="category-footer"><span>Classificação automática</span><span className="auto-tag">ATIVA</span></div>
                  </section>

                  <section className="security-card">
                    <div className="security-mark"><ShieldCheck size={18} /></div>
                    <div><strong>Privacidade em primeiro lugar</strong><p>O acesso usa Open Finance e fica sob seu controle.</p></div>
                    <ArrowUpRight className="security-arrow" size={16} />
                  </section>

                  <div className="last-sync"><Clock3 size={14} /><span>{syncJob?.status === 'Succeeded' ? 'Dados atualizados agora' : 'Atualize para buscar novos lançamentos'}</span></div>
                </aside>
              </section>
            </>
          )}
          </>}

          {activePage === 'installments' && <InstallmentPurchasesView />}

          <footer className="page-footer"><span>Contas Local</span><span>Seus dados, do seu jeito.</span></footer>
        </div>
      </main>
    </div>
  )
}

function InvoiceCard({ invoice }: { invoice: Invoice }) {
  const [expanded, setExpanded] = useState(true)
  return (
    <article className={`invoice-card bank-${invoice.bank.toLowerCase().replace(/[^a-z0-9]+/g, '-')}`}>
      <button className="invoice-card-header" onClick={() => setExpanded((value) => !value)} aria-expanded={expanded}>
        <span className="bank-avatar">{initials(invoice.bank)}</span>
        <span className="bank-details"><strong>{invoice.bank}</strong><span>{invoice.accountName}</span></span>
        <span className="invoice-status"><span className="status-indicator" />{invoice.source === 'official' ? 'Fatura oficial' : 'Estimativa'}</span>
        <span className="invoice-amount"><strong>{formatCurrency.format(invoice.totalAmount)}</strong><small>{invoice.lines.length} lançamentos</small></span>
        <ChevronDown size={18} className={`invoice-chevron ${expanded ? 'expanded' : ''}`} />
      </button>

      {expanded && (
        <div className="invoice-details">
          <div className="invoice-meta-row">
            <div className="invoice-date"><span>FECHAMENTO</span><strong>{invoice.closingDate ? formatDate.format(new Date(`${invoice.closingDate}T12:00:00`)) : '—'}</strong></div>
            <div className="invoice-date"><span>VENCIMENTO</span><strong>{invoice.dueDate ? formatDate.format(new Date(`${invoice.dueDate}T12:00:00`)) : '—'}</strong></div>
            <span className="currency-code">{invoice.currencyCode}</span>
          </div>
          {(invoice.minimumPaymentAmount !== null || invoice.allowsInstallments !== null || invoice.financeCharges.length > 0 || invoice.payments.length > 0) && (
            <section className="invoice-analysis" aria-label="Informações adicionais da fatura">
              <div className="invoice-analysis-metrics">
                {invoice.minimumPaymentAmount !== null && <div className="invoice-analysis-metric"><span>Pagamento mínimo</span><strong>{formatCurrency.format(invoice.minimumPaymentAmount)}</strong></div>}
                {invoice.allowsInstallments !== null && <div className="invoice-analysis-metric"><span>Parcelamento da fatura</span><strong>{invoice.allowsInstallments ? 'Disponível' : 'Não disponível'}</strong></div>}
              </div>
              {invoice.financeCharges.length > 0 && (
                <div className="invoice-analysis-list">
                  <strong>Encargos informados</strong>
                  {invoice.financeCharges.map((charge, index) => <div className="invoice-analysis-row" key={`${charge.type}-${index}`}><span>{providerLabel(charge.type)}{charge.additionalInfo ? ` · ${charge.additionalInfo}` : ''}</span><b>{formatCurrency.format(charge.amount)}</b></div>)}
                </div>
              )}
              {invoice.payments.length > 0 && (
                <div className="invoice-analysis-list">
                  <strong>Pagamentos registrados</strong>
                  {invoice.payments.map((payment, index) => <div className="invoice-analysis-row" key={`${payment.valueType}-${payment.paymentDate}-${index}`}><span>{providerLabel(payment.valueType)}{payment.paymentDate ? ` · ${formatDate.format(new Date(`${payment.paymentDate.slice(0, 10)}T12:00:00`))}` : ''}{payment.paymentMode ? ` · ${providerLabel(payment.paymentMode)}` : ''}</span><b>{formatCurrency.format(payment.amount)}</b></div>)}
                </div>
              )}
            </section>
          )}
          {invoice.lines.length === 0 ? (
            <div className="no-lines">A instituição não retornou lançamentos individuais para esta fatura.</div>
          ) : (
            <div className="transaction-table-wrap">
              <table className="transaction-table">
                <thead><tr><th scope="col">LANÇAMENTO</th><th scope="col">CATEGORIA</th><th scope="col">DATA</th><th scope="col" className="amount-column">VALOR</th></tr></thead>
                <tbody>
                  {invoice.lines.map((line, index) => (
                    <tr key={`${line.postedOn}-${line.description}-${index}`}>
                      <td>
                        <div className="transaction-cell-content">
                          <span className="transaction-icon">{line.amount < 0 ? <ArrowUpRight size={15} /> : <ArrowDownLeft size={15} />}</span>
                          <span className="transaction-text">
                            <span className="transaction-description" title={line.description}>{line.description}</span>
                            {(line.merchantName || line.merchantBusinessName || line.merchantCnpj) && (line.merchantName?.toLocaleLowerCase('pt-BR') !== line.description.toLocaleLowerCase('pt-BR') || line.merchantBusinessName || line.merchantCnpj) && <span className="transaction-meta">Estabelecimento · {line.merchantName ?? line.merchantBusinessName}{line.merchantBusinessName && line.merchantBusinessName !== line.merchantName ? ` · ${line.merchantBusinessName}` : ''}{line.merchantCnpj ? ` · CNPJ ${line.merchantCnpj}` : ''}{line.merchantCnae ? ` · CNAE ${line.merchantCnae}` : ''}</span>}
                            {line.billPostDate && line.billPostDate !== line.postedOn && <span className="transaction-meta">Vínculo à fatura · {formatDate.format(new Date(`${line.billPostDate}T12:00:00`))}</span>}
                            {isInstallment(line) && (
                              <span className="installment-detail">
                                {line.installmentNumber !== null && line.totalInstallments !== null
                                  ? `Parcela ${line.installmentNumber} de ${line.totalInstallments}${line.totalInstallments > line.installmentNumber ? ` · faltam ${line.totalInstallments - line.installmentNumber}` : ' · última parcela'}`
                                  : 'Compra parcelada · número de parcelas indisponível'}
                              </span>
                            )}
                            {isInstallment(line) && (
                              <span className="installment-total">
                                {line.installmentPurchaseTotalAmount !== null
                                  ? `Valor total ${formatCurrency.format(Math.abs(line.installmentPurchaseTotalAmount))}`
                                  : 'Valor total contratado indisponível'}
                                {estimatedRemainingAmount(line) !== null && ` · saldo futuro estimado ${formatCurrency.format(estimatedRemainingAmount(line)!)}`}
                                {line.purchaseDate && ` · compra em ${formatDate.format(new Date(`${line.purchaseDate}T12:00:00`))}`}
                              </span>
                            )}
                            {line.category === 'Outros' && line.providerCategory && <span className="transaction-meta">Categoria da instituição · {line.providerCategory}</span>}
                            {(line.merchantCategory || line.payeeMcc) && <span className="transaction-meta">Atividade do estabelecimento{line.merchantCategory ? ` · ${line.merchantCategory}` : ''}{line.payeeMcc ? ` · MCC ${line.payeeMcc}` : ''}</span>}
                            {line.operationType && !['PAGAMENTO', 'PAYMENT'].includes(line.operationType.toUpperCase()) && <span className="transaction-detail operation-detail">{providerLabel(line.operationType)}{line.operationTypeAdditionalInfo ? ` · ${line.operationTypeAdditionalInfo}` : ''}</span>}
                            {line.feeType && <span className="transaction-meta">Tarifa · {providerLabel(line.feeType)}{line.feeTypeAdditionalInfo ? ` · ${line.feeTypeAdditionalInfo}` : ''}</span>}
                            {line.otherCreditsType && <span className="transaction-meta">Crédito · {providerLabel(line.otherCreditsType)}{line.otherCreditsAdditionalInfo ? ` · ${line.otherCreditsAdditionalInfo}` : ''}</span>}
                            {line.providerStatus === 'PENDING' && <span className="transaction-detail pending-detail">Em aberto{line.billForecastMonth ? ` · entra na fatura de ${monthLabel(line.billForecastMonth)}` : ' · sem vínculo à fatura fechada'}</span>}
                          </span>
                        </div>
                      </td>
                      <td><span className="category-pill">{line.category}</span></td>
                      <td className="date-cell"><span>{formatDate.format(new Date(`${line.postedOn}T12:00:00`))}</span>{line.transactionDateTime && <small className="date-time">{formatTransactionTime.format(new Date(line.transactionDateTime))}</small>}</td>
                      <td className={`amount-column amount-value ${line.amount < 0 ? 'expense-value' : ''}`}>{formatCurrency.format(Math.abs(line.amount))}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}
    </article>
  )
}

function InstallmentPurchasesView() {
  const query = useQuery({
    queryKey: ['installment-purchases'],
    queryFn: ({ signal }) => financeApi.installmentPurchases(signal),
    staleTime: 30_000,
  })
  const purchases: InstallmentPurchase[] = query.data ?? []
  const activePurchases = purchases.filter((purchase) => purchase.remainingInstallments > 0)
  const remainingInstallments = activePurchases.reduce((sum, purchase) => sum + purchase.remainingInstallments, 0)
  const estimatedBalance = activePurchases.reduce((sum, purchase) => sum + purchase.estimatedRemainingAmount, 0)

  return (
    <section className="installments-page" aria-label="Compras parceladas">
      <div className="installment-summary summary-grid">
        <article className="summary-card total-card">
          <div className="summary-card-top"><span className="summary-label">COMPRAS EM ANDAMENTO</span><span className="summary-icon lavender"><ShoppingCart size={17} /></span></div>
          <div className="summary-number">{query.isLoading ? '—' : activePurchases.length}</div>
          <div className="summary-foot">Planos com parcelas restantes</div>
        </article>
        <article className="summary-card cards-card">
          <div className="summary-card-top"><span className="summary-label">PARCELAS RESTANTES</span><span className="summary-icon mint"><CreditCard size={17} /></span></div>
          <div className="summary-number">{query.isLoading ? '—' : remainingInstallments}</div>
          <div className="summary-foot">Contagem informada pela instituição</div>
        </article>
        <article className="summary-card sync-card">
          <div className="summary-card-top"><span className="summary-label">SALDO FUTURO ESTIMADO</span><span className="summary-icon sand"><Banknote size={17} /></span></div>
          <div className="summary-number">{query.isLoading ? '—' : formatCurrency.format(estimatedBalance)}</div>
          <div className="summary-foot">Estimativa baseada nas parcelas conhecidas</div>
        </article>
      </div>

      <div className="installment-section-heading">
        <div><h2>Seus parcelamentos</h2><p>{purchases.length} {purchases.length === 1 ? 'compra identificada' : 'compras identificadas'}</p></div>
      </div>

      {query.isLoading ? (
        <div className="installment-loading" role="status">Carregando compras parceladas…</div>
      ) : query.isError ? (
        <div className="error-panel" role="alert">
          <div className="error-icon"><WifiOff size={19} /></div>
          <div><strong>Não foi possível carregar os parcelamentos</strong><p>{query.error.message}</p></div>
          <button className="button button-quiet" onClick={() => void query.refetch()}>Tentar novamente</button>
        </div>
      ) : purchases.length === 0 ? (
        <div className="installment-empty">
          <div className="empty-card"><ShoppingCart size={24} /><span /><span /></div>
          <h3>Nenhuma compra parcelada encontrada</h3>
          <p>Sincronize suas contas. Os planos aparecem quando a instituição fornece o número e o total de parcelas.</p>
        </div>
      ) : (
        <div className="installment-card-grid">
          {purchases.map((purchase) => {
            const progress = Math.min(100, Math.round((purchase.currentInstallment / purchase.totalInstallments) * 100))
            const isActive = purchase.remainingInstallments > 0
            const progressLabel = purchase.currentInstallment === 0
              ? `Nenhuma confirmada · ${purchase.totalInstallments} restantes`
              : `${purchase.currentInstallment} de ${purchase.totalInstallments} confirmadas`
            return (
              <article className="installment-plan-card" key={`${purchase.accountId}-${purchase.purchaseDate}-${purchase.description}-${purchase.totalInstallments}`}>
                <div className="installment-plan-top">
                  <div className="installment-bank"><span className="bank-avatar">{initials(purchase.bank)}</span><span><strong>{purchase.bank}</strong><small>{purchase.accountName}</small></span></div>
                  <span className={`plan-status ${isActive ? 'plan-status-active' : 'plan-status-complete'}`}>{isActive ? 'Em andamento' : 'Concluída'}</span>
                </div>
                <h3 title={purchase.description}>{purchase.description}</h3>
                <p className="installment-purchase-date">Compra em {formatDate.format(new Date(`${purchase.purchaseDate}T12:00:00`))}{purchase.purchaseDateIsEstimated ? ' · data aproximada' : ''}</p>

                <div className="installment-progress-label"><span>{progressLabel}</span><strong>{progress}%</strong></div>
                <div className="installment-progress-track" role="progressbar" aria-label={`Progresso de ${purchase.description}`} aria-valuemin={0} aria-valuemax={purchase.totalInstallments} aria-valuenow={purchase.currentInstallment}>
                  <span style={{ width: `${progress}%` }} />
                </div>

                <div className="installment-metrics">
                  <div><span>{isActive ? 'Próxima parcela' : 'Valor da parcela'}</span><strong>{formatCurrency.format(purchase.installmentAmount)}</strong></div>
                  <div><span>{purchase.totalAmountIsEstimated ? 'Total estimado' : 'Total da compra'}</span><strong>{formatCurrency.format(purchase.totalAmountIsEstimated ? purchase.estimatedTotalAmount : purchase.purchaseTotalAmount ?? purchase.estimatedTotalAmount)}</strong></div>
                  <div><span>Parcelas restantes</span><strong>{purchase.remainingInstallments}</strong></div>
                  <div><span>Saldo futuro estimado</span><strong>{formatCurrency.format(purchase.estimatedRemainingAmount)}</strong></div>
                </div>

                <div className="installment-plan-footer">
                  {purchase.upcomingInstallmentNumber !== null && <span>Parcela {purchase.upcomingInstallmentNumber} pendente</span>}
                  {purchase.billForecastMonth && <span>Fatura prevista para {monthLabel(purchase.billForecastMonth)}</span>}
                  {isActive && purchase.upcomingInstallmentNumber === null && <span>Próxima parcela ainda não lançada</span>}
                </div>
              </article>
            )
          })}
        </div>
      )}

      <div className="installment-disclosure"><ShieldCheck size={15} /><span>O progresso considera apenas parcelas confirmadas. Lançamentos pendentes permanecem no saldo a pagar e aparecem como próxima parcela quando a instituição os informa. Como a Pluggy não fornece um identificador único de compra em conexões Open Finance, o agrupamento usa banco, descrição, data e quantidade de parcelas, então compras semelhantes podem exigir conferência. Totais e saldo são estimativas quando a instituição não os informa.</span></div>
    </section>
  )
}

function EmptyState({ month, configured, onSync, syncing }: { month: string; configured: boolean; onSync: () => void; syncing: boolean }) {
  return (
    <div className="empty-state">
      <div className="empty-illustration"><div className="empty-orbit orbit-one" /><div className="empty-orbit orbit-two" /><div className="empty-card"><CreditCard size={24} /><span /><span /></div><span className="empty-spark spark-one">✦</span><span className="empty-spark spark-two">✧</span></div>
      <h3>Nenhuma fatura em {monthLabel(month)}</h3>
      <p>{configured ? 'Busque os dados mais recentes das suas instituições para preencher este período.' : 'Configure as conexões Pluggy para buscar faturas e lançamentos neste período.'}</p>
      {configured ? (
        <button className="button button-primary" onClick={onSync} disabled={syncing}>{syncing ? <LoaderCircle size={16} className="spin" /> : <RefreshCw size={15} />}{syncing ? 'Sincronizando' : 'Sincronizar contas'}</button>
      ) : (
        <div className="setup-hint"><FileText size={15} /><code>PLUGGY_ITEMS_JSON</code><span>· veja o README</span></div>
      )}
      <div className="empty-foot"><ShieldCheck size={14} /> Nenhum dado financeiro é enviado para fora deste ambiente</div>
    </div>
  )
}

function DashboardSkeleton() {
  return (
    <div className="skeleton-layout" aria-label="Carregando faturas" aria-busy="true">
      <div className="skeleton-summary">{[0, 1, 2].map((item) => <div className="skeleton skeleton-card" key={item} />)}</div>
      <div className="skeleton-content"><div className="skeleton skeleton-main" /><div className="skeleton skeleton-side" /></div>
    </div>
  )
}
