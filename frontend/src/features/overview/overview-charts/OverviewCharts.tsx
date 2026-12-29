import { CalendarDays, Sparkles } from 'lucide-react'
import {
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  Pie,
  PieChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts'
import { formatCompactCurrency, formatCurrency } from '../../../shared/formatters'

const chartColors = ['#8eae76', '#b4a0ca', '#d9b473', '#7eb1a6', '#d58d7e', '#8c9baa']

export interface InvoiceHistoryPoint {
  month: string
  total: number | null
}

export interface CategoryChartPoint {
  name: string
  value: number
}

export default function OverviewCharts({
  monthLabel,
  invoiceHistory,
  historyLoading,
  historyErrorCount,
  categories,
  categoryTotal,
}: {
  monthLabel: string
  invoiceHistory: InvoiceHistoryPoint[]
  historyLoading: boolean
  historyErrorCount: number
  categories: CategoryChartPoint[]
  categoryTotal: number
}) {
  return (
    <section className="overview-charts" aria-label="Gráficos financeiros">
      <article className="insight-card overview-chart-card">
        <div className="overview-section-heading"><div><h2>Evolução das faturas</h2><p>Total por mês nos últimos seis meses</p></div><span className="small-chart-icon"><CalendarDays size={15} /></span></div>
        {historyLoading ? <div className="chart-empty" role="status">Carregando histórico das faturas…</div> : (
          <>
            <div className="invoice-history-chart" role="img" aria-label="Gráfico de barras com os totais das faturas nos últimos seis meses">
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={invoiceHistory} margin={{ top: 8, right: 5, left: -16, bottom: 0 }}>
                  <CartesianGrid vertical={false} stroke="#edf1ed" />
                  <XAxis dataKey="month" axisLine={false} tickLine={false} tick={{ fill: '#89958c', fontSize: 11 }} tickMargin={9} />
                  <YAxis axisLine={false} tickLine={false} tick={{ fill: '#a0aaa3', fontSize: 10 }} tickFormatter={(value: number) => formatCompactCurrency.format(value)} width={58} />
                  <Tooltip formatter={(value) => formatCurrency.format(Number(value ?? 0))} labelFormatter={(label) => `Mês: ${label}`} cursor={{ fill: '#f6f8f5' }} contentStyle={{ border: '1px solid #e4ebe4', borderRadius: 8, boxShadow: '0 5px 18px rgba(37,55,42,.1)', fontSize: 12 }} />
                  <Bar dataKey="total" name="Total das faturas" fill="#8eae76" radius={[5, 5, 0, 0]} maxBarSize={38} />
                </BarChart>
              </ResponsiveContainer>
            </div>
            {historyErrorCount > 0 && <p className="chart-note" role="status">Não foi possível carregar {historyErrorCount} {historyErrorCount === 1 ? 'mês' : 'meses'} do histórico.</p>}
          </>
        )}
      </article>

      <article className="insight-card overview-chart-card">
        <div className="overview-section-heading"><div><h2>Gastos por categoria</h2><p>Lançamentos classificados em {monthLabel}</p></div><span className="small-chart-icon"><Sparkles size={15} /></span></div>
        {categories.length === 0 ? <div className="chart-empty">As categorias aparecem quando houver lançamentos na fatura.</div> : (
          <div className="category-chart-layout">
            <div className="category-donut" role="img" aria-label={`Gráfico de rosca com ${categories.length} categorias e total de ${formatCurrency.format(categoryTotal)}`}>
              <ResponsiveContainer width="100%" height="100%">
                <PieChart>
                  <Pie data={categories} dataKey="value" nameKey="name" innerRadius={48} outerRadius={69} paddingAngle={2} stroke="none">
                    {categories.map((category, index) => <Cell key={category.name} fill={chartColors[index % chartColors.length]} />)}
                  </Pie>
                  <Tooltip formatter={(value) => formatCurrency.format(Number(value ?? 0))} contentStyle={{ border: '1px solid #e4ebe4', borderRadius: 8, boxShadow: '0 5px 18px rgba(37,55,42,.1)', fontSize: 12 }} />
                </PieChart>
              </ResponsiveContainer>
              <div className="category-donut-center"><strong>{categories.length}</strong><span>categorias</span></div>
            </div>
            <div className="category-legend" aria-label="Valores por categoria">
              {categories.map((category, index) => (
                <div className="category-legend-row" key={category.name}>
                  <span className="category-legend-name"><i style={{ background: chartColors[index % chartColors.length] }} />{category.name}</span>
                  <strong>{formatCurrency.format(category.value)}</strong>
                </div>
              ))}
            </div>
          </div>
        )}
      </article>
    </section>
  )
}
