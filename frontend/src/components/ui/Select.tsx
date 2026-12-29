import type { SelectHTMLAttributes } from 'react'

export interface SelectOption {
  value: string
  label: string
}

interface SelectProps extends Omit<SelectHTMLAttributes<HTMLSelectElement>, 'onChange' | 'value'> {
  value: string
  options: SelectOption[]
  onValueChange: (value: string) => void
}

export function Select({ value, options, onValueChange, ...props }: SelectProps) {
  return (
    <select {...props} value={value} onChange={(event) => onValueChange(event.currentTarget.value)}>
      {options.map((option) => <option value={option.value} key={option.value}>{option.label}</option>)}
    </select>
  )
}
