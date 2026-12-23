export type InvoiceSource = 'official' | 'estimated'

export interface InvoiceLine {
  postedOn: string
  description: string
  amount: number
  category: string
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
  configured: boolean
  credentialConfigured: boolean
  connections: number
  maxConnections: number
  error: string | null
}

export interface SyncJob {
  id: string
  status: 'Pending' | 'Processing' | 'Succeeded' | 'Failed'
  attempts: number
  createdAtUtc: string
  completedAtUtc: string | null
  lastError: string | null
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

  return response.json() as Promise<T>
}

export const financeApi = {
  invoices: (month: string, signal?: AbortSignal) =>
    request<InvoiceMonth>(`/api/v1/invoices?month=${encodeURIComponent(month)}`, { signal }),

  installmentPurchases: (signal?: AbortSignal) =>
    request<InstallmentPurchase[]>('/api/v1/installment-purchases', { signal }),

  pluggyStatus: (signal?: AbortSignal) =>
    request<PluggyStatus>('/api/v1/integrations/pluggy/status', { signal }),

  createSyncJob: (idempotencyKey: string) =>
    request<SyncJob>('/api/v1/sync-jobs', {
      method: 'POST',
      headers: { 'Idempotency-Key': idempotencyKey },
    }),

  syncJob: (id: string, signal?: AbortSignal) =>
    request<SyncJob>(`/api/v1/sync-jobs/${encodeURIComponent(id)}`, { signal }),
}
