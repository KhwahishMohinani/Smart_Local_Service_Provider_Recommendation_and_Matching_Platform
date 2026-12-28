import { ArrowLeft } from 'lucide-react'
import { useLayoutEffect, useRef, type ReactNode, type Ref } from 'react'
import { Link } from 'react-router-dom'
import type { RowAction } from './RowActionsMenu'
import { StatusPill } from './StatusPill'

interface BackLink {
  to: string
  label: string
}

interface DetailPageProps {
  back: BackLink
  eyebrow: string
  title: string
  status: string
  description?: string
  actions?: ReactNode
  children: ReactNode
}

export function DetailPage({ back, eyebrow, title, status, description, actions, children }: DetailPageProps) {
  const pageRef = useRef<HTMLDivElement>(null)

  // The workspace keeps its scroll position between routes, so start each details page at the top.
  useLayoutEffect(() => {
    pageRef.current?.closest('.app-main')?.scrollTo({ top: 0 })
  }, [])

  return (
    <div className="workspace-page" ref={pageRef}>
      <Link className="provider-back-link" to={back.to}>
        <ArrowLeft size={16} aria-hidden="true" />
        {back.label}
      </Link>

      <section className="workspace-hero">
        <div>
          <p className="eyebrow">{eyebrow}</p>
          <div className="provider-detail-title">
            <h1>{title}</h1>
            <StatusPill status={status} />
          </div>
          {description ? <p className="detail-description">{description}</p> : null}
        </div>
        {actions}
      </section>

      {children}
    </div>
  )
}

export function DetailFallback({ back, message, isError = false }: { back: BackLink; message: string; isError?: boolean }) {
  return (
    <div className="workspace-page">
      <section className="workspace-card">
        {isError ? (
          <>
            <p className="form-error" role="alert">
              {message}
            </p>
            <Link className="secondary-link" to={back.to}>
              Back to {back.label.toLowerCase()}
            </Link>
          </>
        ) : (
          <p>{message}</p>
        )}
      </section>
    </div>
  )
}

export function DetailActions({ actions, isBusy = false }: { actions: RowAction[]; isBusy?: boolean }) {
  if (actions.length === 0) {
    return null
  }

  return (
    <div className="action-row detail-actions">
      {actions.map((action) => (
        <button
          key={action.id}
          type="button"
          className={action.tone === 'danger' ? 'secondary-button detail-action-danger' : undefined}
          disabled={isBusy}
          onClick={action.onSelect}
        >
          {action.label}
        </button>
      ))}
    </div>
  )
}

export function DetailMessages({
  error,
  statusMessage,
  statusRef,
}: {
  error?: string
  statusMessage?: string
  statusRef?: Ref<HTMLParagraphElement>
}) {
  return (
    <>
      {error ? (
        <p className="dashboard-alert form-error" role="alert">
          {error}
        </p>
      ) : null}
      {statusMessage ? (
        <p ref={statusRef} tabIndex={-1} className="dashboard-alert status-message" role="status">
          {statusMessage}
        </p>
      ) : null}
    </>
  )
}

export function DetailItem({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div>
      <dt>{label}</dt>
      <dd>{children}</dd>
    </div>
  )
}
