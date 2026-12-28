import { ClipboardList, KeyRound, Star, UserCheck } from 'lucide-react'
import { DashboardPanel } from '../DashboardPanel'

const STEPS = [
  { icon: ClipboardList, title: 'Request a service', description: 'Choose what you need, where, and when.' },
  { icon: UserCheck, title: 'Get matched', description: 'We offer your request to a verified provider nearby.' },
  { icon: KeyRound, title: 'Share the start code', description: 'Give the provider your 4-digit code when they arrive.' },
  { icon: Star, title: 'Rate the job', description: 'Pay the provider offline, then leave a rating.' },
]

export function HowItWorksPanel() {
  return (
    <DashboardPanel title="How it works">
      <ol className="how-it-works">
        {STEPS.map(({ icon: Icon, title, description }) => (
          <li key={title}>
            <span className="stat-card-icon stat-card-icon-accent" aria-hidden="true">
              <Icon size={20} />
            </span>
            <strong>{title}</strong>
            <p className="field-hint">{description}</p>
          </li>
        ))}
      </ol>
    </DashboardPanel>
  )
}
