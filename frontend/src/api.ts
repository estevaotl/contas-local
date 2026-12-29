export type InvoiceSource = 'official' | 'estimated' | 'demo'

export interface InvoiceLine {
  transactionId: number
  postedOn: string
  description: string
  amount: number
  category: string
  isCategoryCustom: boolean
  accountName: string
  installmentNumber: number | null
  totalInstallments: number | null
  installmentPurchaseTotalAmount: number | null
  paymentType: string | null
  purchaseDate: string | null
  providerStatus: string | null
  billForecastMonth: string | null
  operationType: string | null
  operationTypeAdditionalInfo: string | null
  providerCategory: string | null
  merchantName: string | null
  merchantBusinessName: string | null
  merchantCnpj: string | null
  merchantCnae: string | null
  merchantCategory: string | null
  payeeMcc: number | null
  billPostDate: string | null
  transactionDateTime: string | null
  feeType: string | null
  feeTypeAdditionalInfo: string | null
  otherCreditsType: string | null
  otherCreditsAdditionalInfo: string | null
}

export interface InvoiceFinanceCharge {
  type: string
  amount: number
  currencyCode: string
  additionalInfo: string | null
}

export interface InvoicePayment {
  valueType: string
  paymentDate: string | null
  paymentMode: string | null
  amount: number
  currencyCode: string
}

export interface Invoice {
  accountId: number
  bank: string
  accountName: string
  totalAmount: number
  currencyCode: string
  dueDate: string | null
  closingDate: string | null
  source: InvoiceSource
  minimumPaymentAmount: number | null
  allowsInstallments: boolean | null
  financeCharges: InvoiceFinanceCharge[]
  payments: InvoicePayment[]
  lines: InvoiceLine[]
}

export interface InstallmentPurchase {
  accountId: number
  bank: string
  accountName: string
  description: string
  category: string
  purchaseDate: string
  purchaseDateIsEstimated: boolean
  currentInstallment: number
  totalInstallments: number
  installmentAmount: number
  purchaseTotalAmount: number | null
  estimatedTotalAmount: number
  totalAmountIsEstimated: boolean
  upcomingInstallmentNumber: number | null
  remainingInstallments: number
  estimatedRemainingAmount: number
  providerStatus: string | null
  billForecastMonth: string | null
  operationType: string | null
}

export interface InvoiceMonth {
  month: string
  invoices: Invoice[]
  transactionCount: number
  note: string | null
}

export interface PluggyStatus {
  demoMode: boolean
  configured: boolean
  credentialConfigured: boolean
  connections: number
  maxConnections: number
  error: string | null
}

export interface InstitutionAccount {
  id: number
  name: string
  kind: string
}

export interface Institution {
  bank: string
  provider: string
  accounts: InstitutionAccount[]
}

export interface SyncJob {
  id: string
  status: 'Pending' | 'Processing' | 'Succeeded' | 'Failed'
  attempts: number
  createdAtUtc: string
  completedAtUtc: string | null
  lastError: string | null
}

export type ReportFormat = 'pdf' | 'xls' | 'xlsx' | 'csv'

export interface ReportJob {
  id: string
  month: string
  format: ReportFormat
  institutionBank: string | null
  status: 'Pending' | 'Processing' | 'Succeeded' | 'Failed'
  createdAtUtc: string
  completedAtUtc: string | null
  lastError: string | null
  fileName: string | null
}

export class ApiError extends Error {
  readonly status: number

  constructor(message: string, status: number) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(path, {
    ...init,
    headers: {
      Accept: 'application/json',
      ...init?.headers,
    },
  })

  if (!response.ok) {
    const payload = await response.json().catch(() => null) as { detail?: string; title?: string } | null
    throw new ApiError(payload?.detail ?? payload?.title ?? 'Não foi possível concluir a solicitação.', response.status)
  }

  if (response.status === 204) return undefined as T

  return response.json() as Promise<T>
}

export const financeApi = {
  invoices: (month: string, signal?: AbortSignal) =>
    request<InvoiceMonth>(`/api/v1/invoices?month=${encodeURIComponent(month)}`, { signal }),

  installmentPurchases: (signal?: AbortSignal) =>
    request<InstallmentPurchase[]>('/api/v1/installment-purchases', { signal }),

  setTransactionCategory: (transactionId: number, category: string | null) =>
    request<void>(`/api/v1/transactions/${transactionId}/category`, {
      method: 'PATCH',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ category }),
    }),

  pluggyStatus: (signal?: AbortSignal) =>
    request<PluggyStatus>('/api/v1/integrations/pluggy/status', { signal }),

  institutions: (signal?: AbortSignal) =>
    request<Institution[]>('/api/v1/institutions', { signal }),

  createSyncJob: (idempotencyKey: string) =>
    request<SyncJob>('/api/v1/sync-jobs', {
      method: 'POST',
      headers: { 'Idempotency-Key': idempotencyKey },
    }),

  syncJob: (id: string, signal?: AbortSignal) =>
    request<SyncJob>(`/api/v1/sync-jobs/${encodeURIComponent(id)}`, { signal }),

  createReport: (month: string, format: ReportFormat, institutionBank: string | null) =>
    request<ReportJob>('/api/v1/reports', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ month, format, institutionBank }),
    }),

  reportJob: (id: string, signal?: AbortSignal) =>
    request<ReportJob>(`/api/v1/reports/${encodeURIComponent(id)}`, { signal }),

  downloadReport: async (id: string) => {
    const response = await fetch(`/api/v1/reports/${encodeURIComponent(id)}/download`, {
      headers: { Accept: '*/*' },
    })
    if (!response.ok) {
      const payload = await response.json().catch(() => null) as { detail?: string; title?: string } | null
      throw new ApiError(payload?.detail ?? payload?.title ?? 'Não foi possível baixar o relatório.', response.status)
    }

    const disposition = response.headers.get('Content-Disposition') ?? ''
    const encodedName = disposition.match(/filename\*=UTF-8''([^;]+)/i)?.[1]
    const plainName = disposition.match(/filename="?([^";]+)"?/i)?.[1]
    let fileName = plainName ?? 'relatorio'
    if (encodedName) {
      try {
        fileName = decodeURIComponent(encodedName)
      } catch {
        fileName = encodedName
      }
    }
    return { blob: await response.blob(), fileName }
  },
}
