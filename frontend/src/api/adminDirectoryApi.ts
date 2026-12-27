import { sendJson } from './http'
import type { ServiceRequestStatus } from './serviceRequestApi'

export interface AdminListQuery {
  filters: Readonly<Record<string, string>>
  customerId: string
  page: number
}

export interface PagedList<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
}

export interface AdminCustomer {
  id: string
  fullName: string
  email: string
  mobileNumber: string | null
  isActive: boolean
  joinedAtUtc: string
  requestCount: number
  bookingCount: number
}

export interface AdminServiceRequest {
  id: number
  serviceName: string
  categoryName: string
  customerId: string
  customerName: string
  description: string
  address: string
  preferredDate: string
  preferredTime: string
  customerPrice: number
  status: ServiceRequestStatus
  providerProfileId: number | null
  providerBusinessName: string | null
  createdAtUtc: string
}

export interface AdminBooking {
  id: number
  serviceRequestId: number
  serviceName: string
  categoryName: string
  customerId: string
  customerName: string
  providerProfileId: number
  providerBusinessName: string
  address: string
  slotStart: string
  price: number
  status: string
  paymentStatus: string | null
}

export interface AdminServiceRequestDetail {
  request: AdminServiceRequest
  matchedBookingId: number | null
  bookings: AdminBooking[]
}

export function listAdminCustomers(token: string, query: AdminListQuery): Promise<PagedList<AdminCustomer>> {
  return sendJson(`/api/admin/customers?${toSearchParams(query)}`, { token })
}

export function listAdminRequests(token: string, query: AdminListQuery): Promise<PagedList<AdminServiceRequest>> {
  return sendJson(`/api/admin/requests?${toSearchParams(query)}`, { token })
}

export function listAdminBookings(token: string, query: AdminListQuery): Promise<PagedList<AdminBooking>> {
  return sendJson(`/api/admin/bookings?${toSearchParams(query)}`, { token })
}

export function getAdminRequest(token: string, requestId: number): Promise<AdminServiceRequestDetail> {
  return sendJson(`/api/admin/requests/${requestId}`, { token })
}

function toSearchParams(query: AdminListQuery): string {
  const params = new URLSearchParams({ ...query.filters, page: String(query.page) })
  if (query.customerId) {
    params.set('customerId', query.customerId)
  }
  return params.toString()
}
