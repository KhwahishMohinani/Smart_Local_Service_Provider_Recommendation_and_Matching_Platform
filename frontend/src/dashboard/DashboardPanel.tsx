import { useId, type ReactNode } from 'react'
import { Link } from 'react-router-dom'

interface DashboardPanelProps {
  title: string
  subtitle?: ReactNode
  link?: { to: string; label: string }
  isFeatured?: boolean
  children: ReactNode
}

export function DashboardPanel({ title, subtitle, link, isFeatured = false, children }: DashboardPanelProps) {
  const titleId = useId()

  return (
    <section
      className={isFeatured ? 'dashboard-panel dashboard-panel-featured' : 'dashboard-panel'}
      aria-labelledby={titleId}
    >
      <header className="dashboard-panel-header">
        <div>
          <h2 id={titleId}>{title}</h2>
          {subtitle ? <p className="field-hint">{subtitle}</p> : null}
        </div>
        {link ? (
          <Link className="dashboard-panel-link" to={link.to}>
            {link.label}
          </Link>
        ) : null}
      </header>
      {children}
    </section>
  )
}

export function DashboardEmpty({ children }: { children: ReactNode }) {
  return <p className="dashboard-empty">{children}</p>
}

export function DashboardLoading({ message }: { message: string }) {
  return (
    <section className="dashboard-panel">
      <p className="dashboard-empty">{message}</p>
    </section>
  )
}

export function DashboardError({ message }: { message: string }) {
  return message ? (
    <p className="form-error" role="alert">
      {message}
    </p>
  ) : null
}
