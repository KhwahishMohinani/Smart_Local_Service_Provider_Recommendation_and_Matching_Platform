import { formatStatus } from '../providers/formatStatus'

interface StatusPillProps {
  status: string
}

export function StatusPill({ status }: StatusPillProps) {
  const normalized = status.replaceAll(' ', '').toLowerCase()

  return <span className={`status-pill status-pill-${normalized}`}>{formatStatus(status)}</span>
}
