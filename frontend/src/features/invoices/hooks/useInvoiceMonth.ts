import { useQuery } from '@tanstack/react-query'
import { financeApi } from '../../../api'

export function useInvoiceMonth(month: string) {
  return useQuery({
    queryKey: ['invoices', month],
    queryFn: ({ signal }) => financeApi.invoices(month, signal),
  })
}
