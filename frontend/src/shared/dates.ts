import { formatLongMonth } from './formatters'

export function currentMonth() {
  const now = new Date()
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}`
}

export function monthLabel(month: string) {
  const [year, index] = month.split('-').map(Number)
  return formatLongMonth.format(new Date(year, index - 1, 1))
}

export function moveMonth(month: string, amount: number) {
  const [year, index] = month.split('-').map(Number)
  const date = new Date(year, index - 1 + amount, 1)
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}`
}
