import { sendJson } from './http'

export interface DailyBookingActivity {
  date: string
  bookingCount: number
  bookingValue: number
}

export interface TopService {
  serviceId: number
  serviceName: string
  categoryName: string
  bookingCount: number
}

export interface PendingProvider {
  id: number
  businessName: string
  address: string
  isResubmission: boolean
  submittedAtUtc: string | null
}

export interface AdminDashboardSummary {
  month: string
  totalCustomers: number
  newCustomersInMonth: number
  totalProviders: number
  verifiedProviders: number
  totalBookings: number
  pendingVerifications: number
  dailyActivity: DailyBookingActivity[]
  bookingValue: number
  commissionPercent: number
  commissionAmount: number
  topServices: TopService[]
  pendingProviders: PendingProvider[]
  unpaidJobs: number
}

export function getAdminDashboard(token: string, month: string): Promise<AdminDashboardSummary> {
  return sendJson(`/api/admin/dashboard?month=${encodeURIComponent(month)}`, { token })
}
