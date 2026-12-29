import { useState } from 'react'
import { ArrowDownLeft, ArrowLeft, ArrowRight, ArrowUpRight, CalendarDays, Check, Clock3, CreditCard, LoaderCircle, Search, ShieldCheck, Sparkles, Wifi, WifiOff } from 'lucide-react'
import type { SyncJob } from '../../../api'
import { DashboardSkeleton, EmptyState } from '../../../components/DashboardStates'
import { Button } from '../../../components/ui/Button'
import { Select } from '../../../components/ui/Select'
import { monthLabel } from '../../../shared/dates'
import { formatCurrency } from '../../../shared/formatters'
import { statusLabel } from '../../../shared/sync'
import { normalizeSearch } from '../../../shared/text'
import { InvoiceCard } from '../invoice-card/InvoiceCard'
import { useInvoiceMonth } from '../hooks/useInvoiceMonth'

type InvoicesViewProps = {
  month: string
  onChangeMonth: (amount: number) => void
  demoMode: boolean
  configured: boolean
  connectionCount: number
  maxConnections: number
  connectionLoading: boolean
  isSyncing: boolean
  onSync: () => void
  syncMutationError: string | null
  onDismissSyncMutationError: () => void
  syncQueryError: boolean
  onRetrySyncQuery: () => void
  syncJob: SyncJob | undefined
  onDismissSyncJob: () => void
}

export function InvoicesView({
  month,
  onChangeMonth,
  demoMode,
  configured,
  connectionCount,
  maxConnections,
  connectionLoading,
  isSyncing,
  onSync,
  syncMutationError,
  onDismissSyncMutationError,
  syncQueryError,
  onRetrySyncQuery,
  syncJob,
  onDismissSyncJob,
}: InvoicesViewProps) {
  const [searchText, setSearchText] = useState('')
  const [categoryFilter, setCategoryFilter] = useState('')
  const invoiceQuery = useInvoiceMonth(month)
  const invoices = invoiceQuery.data?.invoices ?? []
  const hasTransactionFilters = searchText.trim().length > 0 || categoryFilter.length > 0
  const normalizedSearch = normalizeSearch(searchText.trim())
  const visibleInvoices = invoices
    .map((invoice) => ({
      ...invoice,
      lines: invoice.lines.filter((line) => {
        const searchableText = normalizeSearch([
          line.description,
          line.merchantName ?? '',
          line.merchantBusinessName ?? '',
          line.category,
        ].join(' '))
        return (!normalizedSearch || searchableText.includes(normalizedSearch))
          && (!categoryFilter || line.category === categoryFilter)
      }),
    }))
    .filter((invoice) => !hasTransactionFilters || invoice.lines.length > 0)
  const availableCategories = [...new Set(invoices.flatMap((invoice) => invoice.lines.map((line) => line.category)))].sort((a, b) => a.localeCompare(b, 'pt-BR'))
  const total = invoices.reduce((sum, invoice) => sum + invoice.totalAmount, 0)
  const categoryTotals = new Map<string, number>()
  for (const invoice of invoices) {
    for (const line of invoice.lines) categoryTotals.set(line.category, (categoryTotals.get(line.category) ?? 0) + Math.abs(line.amount))
  }
  const totals = {
    total,
    official: invoices.filter((invoice) => invoice.source === 'official').length,
    categories: [...categoryTotals.entries()].sort((left, right) => right[1] - left[1]).slice(0, 4),
  }
  const syncFinished = syncJob?.status === 'Succeeded' || syncJob?.status === 'Failed'

  return (
    <>

          <section className="month-bar" aria-label="Selecionar mês da fatura">
            <div className="month-control">
              <button className="month-arrow" aria-label="Mês anterior" onClick={() => onChangeMonth(-1)}><ArrowLeft size={17} /></button>
              <div className="month-title"><CalendarDays size={17} /><span>{monthLabel(month)}</span></div>
              <button className="month-arrow" aria-label="Próximo mês" onClick={() => onChangeMonth(1)}><ArrowRight size={17} /></button>
            </div>
            <div className="month-context"><span className="context-dot" /> Dados do período selecionado</div>
          </section>

          {invoiceQuery.isLoading && <DashboardSkeleton />}
          {invoiceQuery.isError && (
            <div className="error-panel" role="alert">
              <div className="error-icon"><WifiOff size={19} /></div>
              <div><strong>Não foi possível carregar as faturas</strong><p>{invoiceQuery.error.message}</p></div>
              <Button variant="quiet" onClick={() => void invoiceQuery.refetch()}>Tentar novamente</Button>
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
                  <div className="summary-foot"><span className="summary-foot-icon mint-text"><Check size={13} /></span>{demoMode ? 'Dados fictícios de demonstração' : `${totals.official} com valor oficial da instituição`}</div>
                </article>
                <article className="summary-card sync-card">
                  <div className="summary-card-top"><span className="summary-label">{demoMode ? 'AMBIENTE' : 'CONEXÃO'}</span><span className={`summary-icon ${configured || demoMode ? 'mint' : 'sand'}`}>{demoMode ? <Sparkles size={17} /> : configured ? <Wifi size={17} /> : <WifiOff size={17} />}</span></div>
                  <div className="summary-number connection-number">{connectionLoading ? 'Verificando' : demoMode ? 'Demonstração' : configured ? 'Conectada' : 'Pendente'}</div>
                  <div className="summary-foot">{demoMode ? 'Dados fictícios, sem conexão bancária' : `${connectionCount ?? 0} de ${maxConnections ?? 5} conexões configuradas`}</div>
                </article>
              </section>

              {syncMutationError !== null && (
                <div className="sync-banner sync-failed" role="alert">
                  <WifiOff size={16} />
                  <span>{syncMutationError}</span>
                  <button onClick={() => onDismissSyncMutationError()} aria-label="Fechar mensagem">×</button>
                </div>
              )}

              {syncQueryError && (
                <div className="sync-banner sync-failed" role="alert">
                  <WifiOff size={16} />
                  <span>Não foi possível consultar o estado da sincronização.</span>
                  <button className="text-retry" onClick={() => void onRetrySyncQuery()} aria-label="Tentar consultar novamente">Tentar novamente</button>
                </div>
              )}

              {syncJob && (
                <div className={`sync-banner ${syncJob.status === 'Failed' ? 'sync-failed' : syncJob.status === 'Succeeded' ? 'sync-success' : ''}`} role="status">
                  {syncJob.status === 'Succeeded' ? <Check size={16} /> : syncFinished ? <WifiOff size={16} /> : <LoaderCircle size={16} className="spin" />}
                  <span>{syncJob.status === 'Failed' ? syncJob.lastError ?? 'A sincronização falhou.' : `Sincronização ${statusLabel(syncJob.status).toLowerCase()}.`}</span>
                  {syncFinished && <button onClick={() => onDismissSyncJob()} aria-label="Fechar mensagem">×</button>}
                </div>
              )}

              {invoiceQuery.data?.note && invoices.length > 0 && <div className="info-note"><Sparkles size={15} /><span>{invoiceQuery.data.note}</span></div>}

              <section className="content-grid">
                <div className="invoices-section">
                  <div className="section-heading">
                    <div><h2>Suas faturas</h2><p>Valores e lançamentos por cartão</p></div>
                    {visibleInvoices.length > 0 && <span className="result-count">{hasTransactionFilters ? `${visibleInvoices.reduce((count, invoice) => count + invoice.lines.length, 0)} lançamentos` : `${visibleInvoices.length} ${visibleInvoices.length === 1 ? 'fatura' : 'faturas'}`}</span>}
                  </div>

                  {invoices.length > 0 && (
                    <div className="transaction-filters" role="search" aria-label="Filtrar lançamentos">
                      <label className="transaction-search">
                        <Search size={17} aria-hidden="true" />
                        <span className="visually-hidden">Buscar lançamento ou estabelecimento</span>
                        <input value={searchText} onChange={(event) => setSearchText(event.target.value)} placeholder="Buscar lançamento ou estabelecimento" />
                      </label>
                      <label className="category-filter">
                        <span className="visually-hidden">Filtrar por categoria</span>
                        <Select
                          aria-label="Filtrar por categoria"
                          value={categoryFilter}
                          onValueChange={setCategoryFilter}
                          options={[
                            { value: '', label: 'Todas as categorias' },
                            ...availableCategories.map((category) => ({ value: category, label: category })),
                          ]}
                        />
                      </label>
                    </div>
                  )}

                  {invoices.length === 0 ? (
                    <EmptyState month={month} configured={configured ?? false} onSync={() => onSync()} syncing={isSyncing} />
                  ) : visibleInvoices.length === 0 ? (
                    <div className="filter-empty" role="status">Nenhum lançamento corresponde a esses filtros. <button className="text-button" onClick={() => { setSearchText(''); setCategoryFilter('') }}>Limpar filtros</button></div>
                  ) : (
                    <div className="invoice-list">
                      {visibleInvoices.map((invoice) => <InvoiceCard key={invoice.accountId} invoice={invoice} totalLineCount={invoices.find((original) => original.accountId === invoice.accountId)?.lines.length ?? invoice.lines.length} />)}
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
                    <div className="category-footer"><span>Regras automáticas e ajustes seus</span><span className="auto-tag">EDITÁVEL</span></div>
                  </section>

                  <section className="security-card">
                    <div className="security-mark"><ShieldCheck size={18} /></div>
                    <div><strong>Privacidade em primeiro lugar</strong><p>O acesso usa Open Finance e fica sob seu controle.</p></div>
                    <ArrowUpRight className="security-arrow" size={16} />
                  </section>

                  <div className="last-sync"><Clock3 size={14} /><span>{demoMode ? 'Conjunto fictício para demonstração' : syncJob?.status === 'Succeeded' ? 'Dados atualizados agora' : 'Atualize para buscar novos lançamentos'}</span></div>
                </aside>
              </section>
            </>
          )}

    </>
  )
}
