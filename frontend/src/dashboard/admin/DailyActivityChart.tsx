import { lazy, Suspense } from 'react'
import type { DailyBookingActivity } from '../../api/adminDashboardApi'
import { DashboardEmpty } from '../DashboardPanel'

const ActivityAreaChart = lazy(() => import('./ActivityAreaChart'))

export interface DailyActivityChartProps {
  activity: DailyBookingActivity[]
  metric: 'bookingCount' | 'bookingValue'
  metricLabel: string
  emptyMessage: string
  formatValue: (value: number) => string
}

export function DailyActivityChart(props: DailyActivityChartProps) {
  if (props.activity.every((day) => day[props.metric] === 0)) {
    return <DashboardEmpty>{props.emptyMessage}</DashboardEmpty>
  }

  return (
    <Suspense fallback={<div className="dashboard-chart">Loading chart...</div>}>
      <ActivityAreaChart {...props} />
    </Suspense>
  )
}
