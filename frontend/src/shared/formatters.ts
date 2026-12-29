export const formatCurrency = new Intl.NumberFormat('pt-BR', {
  style: 'currency',
  currency: 'BRL',
})

export const formatCompactCurrency = new Intl.NumberFormat('pt-BR', {
  style: 'currency',
  currency: 'BRL',
  notation: 'compact',
  maximumFractionDigits: 1,
})

export const formatLongMonth = new Intl.DateTimeFormat('pt-BR', {
  month: 'long',
  year: 'numeric',
})

export const formatDate = new Intl.DateTimeFormat('pt-BR', {
  day: '2-digit',
  month: 'short',
})

export const formatShortMonth = new Intl.DateTimeFormat('pt-BR', {
  month: 'short',
})

export const formatTransactionTime = new Intl.DateTimeFormat('pt-BR', {
  hour: '2-digit',
  minute: '2-digit',
})
