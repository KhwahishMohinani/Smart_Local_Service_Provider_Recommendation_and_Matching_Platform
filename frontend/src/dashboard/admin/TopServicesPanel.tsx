import type { TopService } from '../../api/adminDashboardApi'
import { DashboardEmpty, DashboardPanel } from '../DashboardPanel'

interface TopServicesPanelProps {
  services: TopService[]
  monthLabel: string
}

export function TopServicesPanel({ services, monthLabel }: TopServicesPanelProps) {
  const highestCount = Math.max(1, ...services.map((service) => service.bookingCount))

  return (
    <DashboardPanel title="Top booked services" subtitle={monthLabel} link={{ to: '/catalogue/services', label: 'Services' }}>
      {services.length === 0 ? (
        <DashboardEmpty>No services were booked in this month.</DashboardEmpty>
      ) : (
        <ol className="bar-list">
          {services.map((service) => (
            <li key={service.serviceId}>
              <div className="bar-list-label">
                <span>
                  <strong>{service.serviceName}</strong>
                  <span className="field-hint">{service.categoryName}</span>
                </span>
                <strong>{service.bookingCount}</strong>
              </div>
              <div className="bar-list-track" aria-hidden="true">
                <div className="bar-list-fill" style={{ width: `${(service.bookingCount / highestCount) * 100}%` }} />
              </div>
            </li>
          ))}
        </ol>
      )}
    </DashboardPanel>
  )
}
