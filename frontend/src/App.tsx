import { useEffect, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  Banknote,
  ChevronDown,
  CircleHelp,
  CreditCard,
  FileDown,
  LayoutDashboard,
  LoaderCircle,
  LockKeyhole,
  RefreshCw,
  ShoppingCart,
  Sparkles,
} from 'lucide-react'
import './App.css'
import { financeApi } from './api'
import { Button } from './components/ui/Button'
import { InstitutionsView } from './features/institutions/InstitutionsView'
import { InstallmentPurchasesView } from './features/installments/InstallmentPurchasesView'
import { InvoicesView } from './features/invoices/invoices-view/InvoicesView'
import { OverviewView } from './features/overview/overview-view/OverviewView'
import { ReportsView } from './features/reports/reports-view'
import { useReportExports } from './features/reports/use-report-exports'
import { currentMonth, monthLabel, moveMonth } from './shared/dates'

type AppPage = 'overview' | 'invoices' | 'installments' | 'reports' | 'institutions'

export default function App() {
  const [month, setMonth] = useState(currentMonth)
  const [activePage, setActivePage] = useState<AppPage>('invoices')
  const [helpOpen, setHelpOpen] = useState(false)
  const [workspaceMenuOpen, setWorkspaceMenuOpen] = useState(false)
  const [jobId, setJobId] = useState<string | null>(null)
  const queryClient = useQueryClient()
  const reportExports = useReportExports()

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

  const syncJob = syncQuery.data
  const isSyncing = createSyncMutation.isPending || syncJob?.status === 'Pending' || syncJob?.status === 'Processing'
  const pluggyStatus = integrationQuery.data
  const pageCopy: Record<AppPage, [string, string]> = {
    overview: ['Visão geral', `Resumo financeiro de ${monthLabel(month)}.`],
    invoices: ['Faturas', 'Acompanhe seus cartões e entenda para onde vai cada real.'],
    installments: ['Compras parceladas', 'Veja o andamento das compras e estime o que ainda falta pagar.'],
    reports: ['Relatórios', 'Exporte os lançamentos das suas faturas.'],
    institutions: ['Instituições', 'Veja as contas e cartões sincronizados neste espaço local.'],
  }
  const [pageTitle, pageDescription] = pageCopy[activePage]

  return (
    <div className="app-shell">
      <aside className="sidebar" aria-label="Navegação principal">
        <a className="brand" href="#conteudo" aria-label="Contas Local, ir para o conteúdo">
          <span className="brand-mark"><span /></span>
          <span className="brand-copy"><strong>contas</strong><small>LOCAL</small></span>
        </a>

        <div className="sidebar-section-label">FINANÇAS</div>
        <nav className="main-nav">
          <button type="button" className={`nav-link ${activePage === 'overview' ? 'active' : ''}`} aria-current={activePage === 'overview' ? 'page' : undefined} onClick={() => setActivePage('overview')}>
            <LayoutDashboard size={19} strokeWidth={1.8} /><span>Visão geral</span>
          </button>
          <button type="button" className={`nav-link ${activePage === 'invoices' ? 'active' : ''}`} aria-current={activePage === 'invoices' ? 'page' : undefined} onClick={() => setActivePage('invoices')}>
            <CreditCard size={19} strokeWidth={1.8} /><span>Faturas</span>{activePage === 'invoices' && <span className="nav-pip" />}
          </button>
          <button type="button" className={`nav-link ${activePage === 'installments' ? 'active' : ''}`} aria-current={activePage === 'installments' ? 'page' : undefined} onClick={() => setActivePage('installments')}>
            <ShoppingCart size={19} strokeWidth={1.8} /><span>Compras parceladas</span>{activePage === 'installments' && <span className="nav-pip" />}
          </button>
          <button type="button" className={`nav-link ${activePage === 'reports' ? 'active' : ''}`} aria-current={activePage === 'reports' ? 'page' : undefined} onClick={() => setActivePage('reports')}>
            <FileDown size={19} strokeWidth={1.8} /><span>Relatórios</span>{activePage === 'reports' && <span className="nav-pip" />}
          </button>
        </nav>

        <div className="sidebar-divider" />
        <div className="sidebar-section-label">CONTA</div>
        <button type="button" className={`nav-link account-nav ${activePage === 'institutions' ? 'active' : ''}`} aria-current={activePage === 'institutions' ? 'page' : undefined} onClick={() => setActivePage('institutions')}>
          <Banknote size={19} strokeWidth={1.8} /><span>Instituições</span>{activePage === 'institutions' && <span className="nav-pip" />}
        </button>

        <div className="sidebar-spacer" />
        <div className="privacy-card">
          <div className="privacy-icon"><LockKeyhole size={16} /></div>
          <strong>Seus dados ficam locais</strong>
          <span>Suas finanças são armazenadas no ambiente que você controla.</span>
        </div>
        <div className="profile-menu-anchor">
          <button type="button" className="profile-row" aria-label="Menu Meu espaço" aria-expanded={workspaceMenuOpen} aria-controls="workspace-menu" onClick={() => setWorkspaceMenuOpen((open) => !open)}>
            <div className="profile-avatar">EL</div>
            <div className="profile-copy"><strong>Meu espaço</strong><span>Conta pessoal</span></div>
            <ChevronDown size={16} className={`profile-chevron ${workspaceMenuOpen ? 'menu-open' : ''}`} />
          </button>
          {workspaceMenuOpen && (
            <div className="workspace-menu" id="workspace-menu" role="menu" aria-label="Opções do Meu espaço">
              <div className="workspace-menu-caption"><LockKeyhole size={15} /><span>Espaço pessoal neste computador</span></div>
              <button type="button" role="menuitem" onClick={() => { setActivePage('institutions'); setWorkspaceMenuOpen(false) }}>Ver instituições</button>
              <button type="button" role="menuitem" onClick={() => { setHelpOpen(true); setWorkspaceMenuOpen(false) }}>Ajuda e privacidade</button>
            </div>
          )}
        </div>
      </aside>

      <main id="conteudo" className="main-content">
        <header className="topbar">
          <div className="breadcrumb"><span>Financeiro</span><span className="breadcrumb-slash">/</span><strong>{pageTitle}</strong></div>
          <div className="topbar-right">
            <span className={`local-badge ${pluggyStatus?.demoMode ? 'demo-badge' : ''}`}><span />{pluggyStatus?.demoMode ? 'Dados fictícios' : 'Ambiente local'}</span>
            <div className="help-anchor">
              <button className="icon-button help-button" aria-label="Ajuda" aria-expanded={helpOpen} aria-controls="help-popover" title="Ajuda" onClick={() => setHelpOpen((open) => !open)}><CircleHelp size={18} /></button>
              {helpOpen && (
                <section className="help-popover" id="help-popover" role="dialog" aria-labelledby="help-title">
                  <div className="help-popover-heading"><h2 id="help-title">Ajuda rápida</h2><button className="help-close" aria-label="Fechar ajuda" onClick={() => setHelpOpen(false)}>×</button></div>
                  <p><strong>Faturas:</strong> navegue pelos meses, busque lançamentos e filtre por categoria.</p>
                  <p><strong>Categorias:</strong> escolha uma categoria no lançamento para criar uma regra para aquele estabelecimento. Selecione “Automática” para remover a regra.</p>
                  <p><strong>Dados locais:</strong> as informações ficam no SQL Server deste ambiente. A sincronização consulta a Pluggy quando há conexões configuradas.</p>
                </section>
              )}
            </div>
          </div>
        </header>

        <div className="page-wrap">
          <section className="page-heading">
            <div>
              <div className="eyebrow"><span className="eyebrow-line" /> SEU DINHEIRO, COM CLAREZA</div>
              <h1>{pageTitle}</h1>
              <p>{pageDescription}</p>
            </div>
              {activePage !== 'reports' && <Button
              className={isSyncing ? 'is-syncing' : ''}
              onClick={() => createSyncMutation.mutate()}
              disabled={isSyncing || !pluggyStatus?.configured}
              title={pluggyStatus?.demoMode ? 'A demonstração usa dados fictícios.' : !pluggyStatus?.configured ? 'Configure uma conexão Pluggy para sincronizar' : undefined}
            >
              {pluggyStatus?.demoMode ? <Sparkles size={16} /> : isSyncing ? <LoaderCircle size={17} className="spin" /> : <RefreshCw size={16} />}
              {pluggyStatus?.demoMode ? 'Modo demonstração' : isSyncing ? 'Sincronizando' : 'Atualizar dados'}
            </Button>}
          </section>

          {activePage === 'invoices' && (
            <InvoicesView
              month={month}
              onChangeMonth={(amount) => setMonth((value) => moveMonth(value, amount))}
              demoMode={pluggyStatus?.demoMode ?? false}
              configured={pluggyStatus?.configured ?? false}
              connectionCount={pluggyStatus?.connections ?? 0}
              maxConnections={pluggyStatus?.maxConnections ?? 5}
              connectionLoading={integrationQuery.isLoading}
              isSyncing={isSyncing}
              onSync={() => createSyncMutation.mutate()}
              syncMutationError={createSyncMutation.isError ? createSyncMutation.error.message : null}
              onDismissSyncMutationError={() => createSyncMutation.reset()}
              syncQueryError={syncQuery.isError}
              onRetrySyncQuery={() => void syncQuery.refetch()}
              syncJob={syncJob}
              onDismissSyncJob={() => setJobId(null)}
            />
          )}

          {activePage === 'overview' && (
            <OverviewView
              month={month}
              demoMode={pluggyStatus?.demoMode ?? false}
              onOpenInvoices={() => setActivePage('invoices')}
              onOpenInstallments={() => setActivePage('installments')}
              onChangeMonth={(amount) => setMonth((value) => moveMonth(value, amount))}
            />
          )}

          {activePage === 'installments' && <InstallmentPurchasesView />}
          {activePage === 'reports' && (
            <ReportsView
              jobs={reportExports.jobs}
              isCreating={reportExports.isCreating}
              createError={reportExports.createError}
              downloadError={reportExports.downloadError}
              onCreate={reportExports.createReport}
              onDownload={reportExports.download}
            />
          )}
          {activePage === 'institutions' && <InstitutionsView demoMode={pluggyStatus?.demoMode ?? false} configured={pluggyStatus?.configured ?? false} />}

          <footer className="page-footer"><span>Contas Local</span><span>Seus dados, do seu jeito.</span></footer>
          {isSyncing && (
            <div className="sync-veil" role="status" aria-live="polite">
              <div className="sync-progress-card">
                <span className="sync-progress-icon"><LoaderCircle size={19} className="spin" /></span>
                <span className="sync-progress-copy">
                  <strong>Sincronizando dados</strong>
                  <small>{syncJob?.status === 'Pending' ? 'Aguardando processamento…' : 'Buscando atualizações das instituições…'}</small>
                </span>
              </div>
            </div>
          )}
        </div>
      </main>
    </div>
  )
}

