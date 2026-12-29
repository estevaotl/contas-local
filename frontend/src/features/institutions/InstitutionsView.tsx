import { useQuery } from '@tanstack/react-query'
import { Banknote, CreditCard, ShieldCheck, WifiOff } from 'lucide-react'
import { financeApi, type Institution } from '../../api'
import { Button } from '../../components/ui/Button'
import { initials } from '../../shared/text'

export function InstitutionsView({ demoMode, configured }: { demoMode: boolean; configured: boolean }) {
  const query = useQuery({
    queryKey: ['institutions'],
    queryFn: ({ signal }) => financeApi.institutions(signal),
    staleTime: 30_000,
  })
  const institutions: Institution[] = query.data ?? []

  return (
    <section className="institutions-page" aria-label="Instituições">
      <div className="institutions-intro insight-card">
        <div className="institutions-intro-heading"><span className="summary-icon mint"><ShieldCheck size={18} /></span><div><h2>Suas instituições neste espaço</h2><p>{demoMode ? 'Esta execução usa instituições fictícias para demonstração.' : configured ? 'Contas e cartões recebidos pela integração Open Finance.' : 'Nenhuma conexão Pluggy está configurada neste ambiente.'}</p></div></div>
        <p>Para adicionar ou remover conexões, ajuste <code>PLUGGY_ITEMS_JSON</code> no arquivo <code>.env</code> e reinicie os serviços. Este painel mostra os dados sincronizados e não altera o acesso bancário.</p>
      </div>

      {query.isLoading ? <div className="installment-loading" role="status">Carregando instituições…</div> : query.isError ? (
        <div className="error-panel" role="alert"><div className="error-icon"><WifiOff size={19} /></div><div><strong>Não foi possível carregar as instituições</strong><p>{query.error.message}</p></div><Button variant="quiet" onClick={() => void query.refetch()}>Tentar novamente</Button></div>
      ) : institutions.length === 0 ? (
        <div className="installment-empty"><div className="empty-card"><Banknote size={24} /><span /><span /></div><h3>Nenhuma instituição sincronizada</h3><p>Configure uma conexão Pluggy para que as contas e cartões apareçam aqui.</p></div>
      ) : (
        <div className="institutions-grid">
          {institutions.map((institution) => (
            <article className="institution-card" key={`${institution.provider}-${institution.bank}`}>
              <div className="institution-card-heading"><span className="bank-avatar">{initials(institution.bank)}</span><div><h3>{institution.bank}</h3><p>{institution.provider === 'demo' ? 'Dados de demonstração' : 'Conectada via Pluggy'}</p></div><span className={`institution-state ${institution.provider === 'demo' ? 'institution-demo' : ''}`}>{institution.provider === 'demo' ? 'Exemplo' : 'Ativa'}</span></div>
              <div className="institution-account-list">
                {institution.accounts.map((account) => <div className="institution-account-row" key={account.id}><span>{account.kind === 'cartao' ? <CreditCard size={16} /> : <Banknote size={16} />}</span><strong>{account.name}</strong><small>{account.kind === 'cartao' ? 'Cartão' : 'Conta'}</small></div>)}
              </div>
            </article>
          ))}
        </div>
      )}
    </section>
  )
}
