import type { LucideIcon } from 'lucide-react'
import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'

type StatTone = 'accent' | 'green' | 'amber' | 'red'

interface StatCardProps {
  icon: LucideIcon
  tone: StatTone
  label: string
  value: string | number
  detail?: string
  to?: string
}

export function StatCardGrid({ children }: { children: ReactNode }) {
  return <div className="stat-card-grid">{children}</div>
}

export function StatCard({ icon: Icon, tone, label, value, detail, to }: StatCardProps) {
  const content = (
    <>
      <span className={`stat-card-icon stat-card-icon-${tone}`} aria-hidden="true">
        <Icon size={20} />
      </span>
      <strong className="stat-card-value">{value}</strong>
      <span className="stat-card-label">{label}</span>
      {detail ? <span className="stat-card-detail">{detail}</span> : null}
    </>
  )

  if (to) {
    return (
      <Link className="stat-card stat-card-link" to={to}>
        {content}
      </Link>
    )
  }

  return <div className="stat-card">{content}</div>
}
