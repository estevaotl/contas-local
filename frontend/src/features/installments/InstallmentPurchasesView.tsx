import { useQuery } from '@tanstack/react-query'
import { Banknote, CreditCard, ShieldCheck, ShoppingCart, WifiOff } from 'lucide-react'
import { financeApi, type InstallmentPurchase } from '../../api'
import { Button } from '../../components/ui/Button'
import { formatCurrency, formatDate } from '../../shared/formatters'
import { initials } from '../../shared/text'
import { monthLabel } from '../../shared/dates'

export function InstallmentPurchasesView() {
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
          <Button variant="quiet" onClick={() => void query.refetch()}>Tentar novamente</Button>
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
                  <div className="installment-bank"><span className="bank-avatar">{initials(purchase.bank)}</span><span className="installment-bank-copy"><strong>{purchase.bank}</strong><small>{purchase.accountName}</small></span></div>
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
