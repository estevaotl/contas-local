import { useState } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { ArrowDownLeft, ArrowUpRight, ChevronDown } from 'lucide-react'
import { financeApi, type Invoice } from '../../../api'
import { categoryOptions } from '../../../shared/categories'
import { monthLabel } from '../../../shared/dates'
import { formatCurrency, formatDate, formatTransactionTime } from '../../../shared/formatters'
import { estimatedRemainingAmount, isInstallment } from '../../../shared/installments'
import { initials, providerLabel } from '../../../shared/text'
import { Select } from '../../../components/ui/Select'

export function InvoiceCard({ invoice, totalLineCount }: { invoice: Invoice; totalLineCount: number }) {
  const [expanded, setExpanded] = useState(true)
  return (
    <article className={`invoice-card bank-${invoice.bank.toLowerCase().replace(/[^a-z0-9]+/g, '-')}`}>
      <button className="invoice-card-header" onClick={() => setExpanded((value) => !value)} aria-expanded={expanded}>
        <span className="bank-avatar">{initials(invoice.bank)}</span>
        <span className="bank-details"><strong>{invoice.bank}</strong><span>{invoice.accountName}</span></span>
        <span className="invoice-status"><span className="status-indicator" />{invoice.source === 'demo' ? 'Fatura de exemplo' : invoice.source === 'official' ? 'Fatura oficial' : 'Estimativa'}</span>
        <span className="invoice-amount"><strong>{formatCurrency.format(invoice.totalAmount)}</strong><small>{invoice.lines.length === totalLineCount ? `${totalLineCount} lançamentos` : `${invoice.lines.length} de ${totalLineCount} lançamentos`}</small></span>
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
                  {invoice.lines.map((line) => <TransactionRow key={line.transactionId} line={line} />)}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}
    </article>
  )
}

function TransactionRow({ line }: { line: Invoice['lines'][number] }) {
  const queryClient = useQueryClient()
  const categoryMutation = useMutation({
    mutationFn: (category: string | null) => financeApi.setTransactionCategory(line.transactionId, category),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['invoices'] }),
  })
  const hasMerchantDetails = Boolean(line.merchantName || line.merchantBusinessName || line.merchantCnpj || line.merchantCnae || line.merchantCategory || line.payeeMcc)
  const hasAdditionalDetails = hasMerchantDetails || line.billPostDate || line.providerCategory || line.operationType || line.feeType || line.otherCreditsType
  const categoryValue = line.isCategoryCustom ? line.category : `automatic:${line.category}`

  return (
    <tr>
      <td>
        <div className="transaction-cell-content">
          <span className="transaction-icon">{line.amount < 0 ? <ArrowUpRight size={15} /> : <ArrowDownLeft size={15} />}</span>
          <span className="transaction-text">
            <span className="transaction-description" title={line.description}>{line.description}</span>
            {isInstallment(line) && <span className="installment-detail">{line.installmentNumber !== null && line.totalInstallments !== null ? `Parcela ${line.installmentNumber} de ${line.totalInstallments}${line.totalInstallments > line.installmentNumber ? ` · faltam ${line.totalInstallments - line.installmentNumber}` : ' · última parcela'}` : 'Compra parcelada · número de parcelas indisponível'}</span>}
            {line.providerStatus === 'PENDING' && <span className="transaction-detail pending-detail">Em aberto{line.billForecastMonth ? ` · entra na fatura de ${monthLabel(line.billForecastMonth)}` : ' · sem vínculo à fatura fechada'}</span>}
            {hasAdditionalDetails && (
              <details className="transaction-extra">
                <summary>Mais informações</summary>
                <div className="transaction-extra-content">
                  {hasMerchantDetails && <span className="transaction-meta">Estabelecimento · {line.merchantName ?? line.merchantBusinessName}{line.merchantBusinessName && line.merchantBusinessName !== line.merchantName ? ` · ${line.merchantBusinessName}` : ''}{line.merchantCnpj ? ` · CNPJ ${line.merchantCnpj}` : ''}{line.merchantCnae ? ` · CNAE ${line.merchantCnae}` : ''}{line.merchantCategory ? ` · ${line.merchantCategory}` : ''}{line.payeeMcc ? ` · MCC ${line.payeeMcc}` : ''}</span>}
                  {line.billPostDate && line.billPostDate !== line.postedOn && <span className="transaction-meta">Vínculo à fatura · {formatDate.format(new Date(`${line.billPostDate}T12:00:00`))}</span>}
                  {isInstallment(line) && <span className="installment-total">{line.installmentPurchaseTotalAmount !== null ? `Valor total ${formatCurrency.format(Math.abs(line.installmentPurchaseTotalAmount))}` : 'Valor total contratado indisponível'}{estimatedRemainingAmount(line) !== null && ` · saldo futuro estimado ${formatCurrency.format(estimatedRemainingAmount(line)!)}`}{line.purchaseDate && ` · compra em ${formatDate.format(new Date(`${line.purchaseDate}T12:00:00`))}`}</span>}
                  {line.providerCategory && <span className="transaction-meta">Categoria da instituição · {line.providerCategory}</span>}
                  {line.operationType && !['PAGAMENTO', 'PAYMENT'].includes(line.operationType.toUpperCase()) && <span className="transaction-detail operation-detail">{providerLabel(line.operationType)}{line.operationTypeAdditionalInfo ? ` · ${line.operationTypeAdditionalInfo}` : ''}</span>}
                  {line.feeType && <span className="transaction-meta">Tarifa · {providerLabel(line.feeType)}{line.feeTypeAdditionalInfo ? ` · ${line.feeTypeAdditionalInfo}` : ''}</span>}
                  {line.otherCreditsType && <span className="transaction-meta">Crédito · {providerLabel(line.otherCreditsType)}{line.otherCreditsAdditionalInfo ? ` · ${line.otherCreditsAdditionalInfo}` : ''}</span>}
                </div>
              </details>
            )}
          </span>
        </div>
      </td>
      <td>
        <label className="category-control">
          <span className="visually-hidden">Categoria de {line.description}</span>
          <Select
            value={categoryValue}
            disabled={categoryMutation.isPending}
            onValueChange={(value) => categoryMutation.mutate(value.startsWith('automatic:') ? null : value)}
            options={[
              { value: `automatic:${line.category}`, label: `Automática · ${line.category}` },
              ...(line.isCategoryCustom && !categoryOptions.includes(line.category) ? [{ value: line.category, label: line.category }] : []),
              ...categoryOptions.map((category) => ({ value: category, label: category })),
            ]}
          />
          {line.isCategoryCustom && <small>Regra personalizada</small>}
          {categoryMutation.isError && <small className="category-error">Não foi possível salvar.</small>}
        </label>
      </td>
      <td className="date-cell"><span>{formatDate.format(new Date(`${line.postedOn}T12:00:00`))}</span>{line.transactionDateTime && <small className="date-time">{formatTransactionTime.format(new Date(line.transactionDateTime))}</small>}</td>
      <td className={`amount-column amount-value ${line.amount < 0 ? 'expense-value' : ''}`}>{formatCurrency.format(Math.abs(line.amount))}</td>
    </tr>
  )
}
