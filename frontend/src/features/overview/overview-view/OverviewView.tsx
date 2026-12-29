import { lazy, Suspense } from 'react'
import { useQueries, useQuery } from '@tanstack/react-query'
import { ArrowLeft, ArrowRight, Banknote, CalendarDays, CreditCard, ShoppingCart, WifiOff } from 'lucide-react'
import { financeApi } from '../../../api'
import { Button } from '../../../components/ui/Button'
import { monthLabel, moveMonth } from '../../../shared/dates'
import { formatCurrency, formatDate, formatShortMonth } from '../../../shared/formatters'
import { initials } from '../../../shared/text'
import { DashboardSkeleton } from '../../../components/DashboardStates'
import { useInvoiceMonth } from '../../invoices/hooks/useInvoiceMonth'

const OverviewCharts = lazy(() => import('../overview-charts/OverviewCharts'))

export function OverviewView({
  month,
  demoMode,
  onOpenInvoices,
  onOpenInstallments,
  onChangeMonth,
}: {
  month: string
  demoMode: boolean
  onOpenInvoices: () => void
  onOpenInstallments: () => void
  onChangeMonth: (amount: number) => void
}) {
  const invoiceQuery = useInvoiceMonth(month)
  const installmentQuery = useQuery({
    queryKey: ['installment-purchases'],
    queryFn: ({ signal }) => financeApi.installmentPurchases(signal),
    staleTime: 30_000,
  })
  const invoices = invoiceQuery.data?.invoices ?? []
  const transactionCount = invoiceQuery.data?.transactionCount ?? 0
  const isLoading = invoiceQuery.isLoading
  const errorMessage = invoiceQuery.isError ? invoiceQuery.error.message : null
  const activePurchases = (installmentQuery.data ?? []).filter((purchase) => purchase.remainingInstallments > 0)
  const futureBalance = activePurchases.reduce((sum, purchase) => sum + purchase.estimatedRemainingAmount, 0)
  const total = invoices.reduce((sum, invoice) => sum + invoice.totalAmount, 0)
  const categoryTotals = new Map<string, number>()
  for (const invoice of invoices) {
    for (const line of invoice.lines)
      categoryTotals.set(line.category, (categoryTotals.get(line.category) ?? 0) + Math.abs(line.amount))
  }
  const historyMonths = Array.from({ length: 6 }, (_, index) => moveMonth(month, index - 5))
  const historyQueries = useQueries({
    queries: historyMonths.map((historyMonth) => ({
      queryKey: ['invoices', historyMonth],
      queryFn: ({ signal }) => financeApi.invoices(historyMonth, signal),
      staleTime: 60_000,
    })),
  })
  const invoiceHistory = historyMonths.map((historyMonth, index) => {
    const [year, monthIndex] = historyMonth.split('-').map(Number)
    const query = historyQueries[index]
    return {
      month: formatShortMonth.format(new Date(year, monthIndex - 1, 1)).replace('.', ''),
      total: query.data?.invoices.reduce((sum, invoice) => sum + invoice.totalAmount, 0) ?? null,
    }
  })
  const historyLoading = historyQueries.some((query) => query.isLoading)
  const historyErrorCount = historyQueries.filter((query) => query.isError).length
  const allCategories = [...categoryTotals.entries()].sort((left, right) => right[1] - left[1])
  const categoryChartData = [
    ...allCategories.slice(0, 5).map(([name, value]) => ({ name, value })),
    ...(allCategories.length > 5 ? [{ name: 'Demais categorias', value: allCategories.slice(5).reduce((sum, [, value]) => sum + value, 0) }] : []),
  ]
  const categoryChartTotal = categoryChartData.reduce((sum, category) => sum + category.value, 0)

  if (isLoading) return <DashboardSkeleton />
  if (errorMessage) {
    return <div className="error-panel overview-error" role="alert"><div className="error-icon"><WifiOff size={19} /></div><div><strong>Não foi possível carregar o resumo</strong><p>{errorMessage}</p></div></div>
  }

  return (
    <div className="overview-page">
      <div className="overview-period">
        <CalendarDays size={17} />
        <button className="month-arrow overview-month-arrow" aria-label="Mês anterior do resumo" onClick={() => onChangeMonth(-1)}><ArrowLeft size={16} /></button>
        <span>Resumo de <strong>{monthLabel(month)}</strong></span>
        <button className="month-arrow overview-month-arrow" aria-label="Próximo mês do resumo" onClick={() => onChangeMonth(1)}><ArrowRight size={16} /></button>
        <Button variant="quiet" onClick={onOpenInvoices}>Abrir faturas</Button>
      </div>
      <section className="summary-grid" aria-label="Resumo financeiro">
        <article className="summary-card total-card">
          <div className="summary-card-top"><span className="summary-label">TOTAL DAS FATURAS</span><span className="summary-icon lavender"><CreditCard size={17} /></span></div>
          <div className="summary-number">{formatCurrency.format(total)}</div>
          <div className="summary-foot">{transactionCount} lançamentos no período</div>
        </article>
        <article className="summary-card cards-card">
          <div className="summary-card-top"><span className="summary-label">CARTÕES COM FATURA</span><span className="summary-icon mint"><CreditCard size={17} /></span></div>
          <div className="summary-number">{invoices.length}<small> {invoices.length === 1 ? 'cartão' : 'cartões'}</small></div>
          <div className="summary-foot">{demoMode ? 'Dados fictícios de demonstração' : 'Faturas do período selecionado'}</div>
        </article>
        <article className="summary-card sync-card">
          <div className="summary-card-top"><span className="summary-label">SALDO FUTURO ESTIMADO</span><span className="summary-icon sand"><Banknote size={17} /></span></div>
          <div className="summary-number">{installmentQuery.isLoading ? '—' : formatCurrency.format(futureBalance)}</div>
          <div className="summary-foot">{activePurchases.length} compras parceladas em andamento</div>
        </article>
      </section>

      <Suspense fallback={<div className="overview-charts" role="status"><div className="insight-card chart-empty" style={{ gridColumn: '1 / -1' }}>Carregando gráficos…</div></div>}>
        <OverviewCharts
          monthLabel={monthLabel(month)}
          invoiceHistory={invoiceHistory}
          historyLoading={historyLoading}
          historyErrorCount={historyErrorCount}
          categories={categoryChartData}
          categoryTotal={categoryChartTotal}
        />
      </Suspense>

      <section className="content-grid overview-grid">
        <div className="insight-card overview-invoices-card">
          <div className="overview-section-heading"><div><h2>Faturas do mês</h2><p>Cartões e valores registrados em {monthLabel(month)}</p></div><button className="text-button" onClick={onOpenInvoices}>Ver detalhes</button></div>
          {invoices.length === 0 ? <div className="category-empty">Nenhuma fatura foi encontrada neste período.</div> : (
            <div className="overview-invoice-list">
              {invoices.map((invoice) => (
                <div className="overview-invoice-row" key={invoice.accountId}>
                  <span className="bank-avatar">{initials(invoice.bank)}</span>
                  <span className="overview-invoice-name"><strong>{invoice.bank}</strong><small>{invoice.accountName}{invoice.dueDate ? ` · vence ${formatDate.format(new Date(`${invoice.dueDate}T12:00:00`))}` : ''}</small></span>
                  <strong className="overview-invoice-amount">{formatCurrency.format(invoice.totalAmount)}</strong>
                </div>
              ))}
            </div>
          )}
        </div>

        <aside className="overview-side">
          <button className="overview-installments-link" onClick={onOpenInstallments}>
            <span className="overview-installments-icon"><ShoppingCart size={18} /></span>
            <span><strong>Compras parceladas</strong><small>Veja parcelas e compromissos futuros</small></span>
            <ArrowRight size={17} />
          </button>
          {installmentQuery.isError && <div className="overview-query-note" role="status">Não foi possível carregar o saldo parcelado agora.</div>}
        </aside>
      </section>
    </div>
  )
}
