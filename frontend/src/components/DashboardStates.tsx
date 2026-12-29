import { CreditCard, FileText, LoaderCircle, RefreshCw, ShieldCheck } from 'lucide-react'
import { Button } from './ui/Button'
import { monthLabel } from '../shared/dates'

export function EmptyState({ month, configured, onSync, syncing }: { month: string; configured: boolean; onSync: () => void; syncing: boolean }) {
  return (
    <div className="empty-state">
      <div className="empty-illustration"><div className="empty-orbit orbit-one" /><div className="empty-orbit orbit-two" /><div className="empty-card"><CreditCard size={24} /><span /><span /></div><span className="empty-spark spark-one">✦</span><span className="empty-spark spark-two">✧</span></div>
      <h3>Nenhuma fatura em {monthLabel(month)}</h3>
      <p>{configured ? 'Busque os dados mais recentes das suas instituições para preencher este período.' : 'Configure as conexões Pluggy para buscar faturas e lançamentos neste período.'}</p>
      {configured ? (
        <Button onClick={onSync} disabled={syncing}>{syncing ? <LoaderCircle size={16} className="spin" /> : <RefreshCw size={15} />}{syncing ? 'Sincronizando' : 'Sincronizar contas'}</Button>
      ) : (
        <div className="setup-hint"><FileText size={15} /><code>PLUGGY_ITEMS_JSON</code><span>· veja o README</span></div>
      )}
      <div className="empty-foot"><ShieldCheck size={14} /> Nenhum dado financeiro é enviado para fora deste ambiente</div>
    </div>
  )
}

export function DashboardSkeleton() {
  return (
    <div className="skeleton-layout" aria-label="Carregando faturas" aria-busy="true">
      <div className="skeleton-summary">{[0, 1, 2].map((item) => <div className="skeleton skeleton-card" key={item} />)}</div>
      <div className="skeleton-content"><div className="skeleton skeleton-main" /><div className="skeleton skeleton-side" /></div>
    </div>
  )
}
