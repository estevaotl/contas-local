import type { SyncJob } from '../api'

export function statusLabel(status: SyncJob['status']) {
  return {
    Pending: 'Na fila',
    Processing: 'Sincronizando',
    Succeeded: 'Concluída',
    Failed: 'Falhou',
  }[status]
}
