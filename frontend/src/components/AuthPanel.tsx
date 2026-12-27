import type { ReactNode } from 'react'

interface AuthPanelProps {
  title: string
  description: string
  children: ReactNode
}

export function AuthPanel({ title, description, children }: AuthPanelProps) {
  return (
    <main className="auth-shell">
      <section className="auth-panel">
        <p className="eyebrow">Smart Local Service</p>
        <h1>{title}</h1>
        <p className="lede">{description}</p>
        {children}
      </section>
    </main>
  )
}
