import type { InvoiceLine } from '../api'

export function isInstallment(line: InvoiceLine) {
  return line.paymentType?.toUpperCase() === 'INSTALLMENT' || (line.totalInstallments ?? 0) > 1
}

export function estimatedRemainingAmount(line: InvoiceLine) {
  if (line.installmentNumber === null || line.totalInstallments === null) return null
  const remainingInstallments = Math.max(0, line.totalInstallments - line.installmentNumber)
  if (remainingInstallments === 0) return null
  if (line.installmentPurchaseTotalAmount !== null)
    return Math.max(0, Math.abs(line.installmentPurchaseTotalAmount) - Math.abs(line.amount) * line.installmentNumber)
  return Math.abs(line.amount) * remainingInstallments
}
