import { useId } from 'react'
import { Area, AreaChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { formatDay } from '../dashboardDates'
import type { DailyActivityChartProps } from './DailyActivityChart'

const ACCENT = '#c45c26'
const AXIS_TICK = { fill: '#5d6c75', fontSize: 12 }

export default function ActivityAreaChart({ activity, metric, metricLabel, formatValue }: DailyActivityChartProps) {
  const gradientId = `chart-fill-${useId().replace(/[^\w-]/g, '')}`

  return (
    <div className="dashboard-chart" role="img" aria-label={`${metricLabel} per day`}>
      <ResponsiveContainer width="100%" height="100%" minWidth={0}>
        <AreaChart data={activity} margin={{ top: 8, right: 12, bottom: 0, left: 0 }}>
          <defs>
            <linearGradient id={gradientId} x1="0" y1="0" x2="0" y2="1">
              <stop offset="0%" stopColor={ACCENT} stopOpacity={0.3} />
              <stop offset="100%" stopColor={ACCENT} stopOpacity={0.02} />
            </linearGradient>
          </defs>
          <CartesianGrid stroke="#d9cfc0" strokeDasharray="3 3" vertical={false} />
          <XAxis
            dataKey="date"
            tickFormatter={(date: string) => String(Number(date.slice(8)))}
            tick={AXIS_TICK}
            tickLine={false}
            axisLine={false}
            minTickGap={16}
          />
          <YAxis
            allowDecimals={false}
            tickFormatter={formatValue}
            tick={AXIS_TICK}
            tickLine={false}
            axisLine={false}
            width="auto"
          />
          <Tooltip
            labelFormatter={(date) => formatDay(String(date))}
            formatter={(value) => [formatValue(Number(value)), metricLabel]}
            contentStyle={{ background: '#fffdf8', border: '1px solid #d9cfc0', borderRadius: 12 }}
          />
          <Area
            type="monotone"
            dataKey={metric}
            stroke={ACCENT}
            strokeWidth={2.5}
            fill={`url(#${gradientId})`}
            isAnimationActive={false}
          />
        </AreaChart>
      </ResponsiveContainer>
    </div>
  )
}
