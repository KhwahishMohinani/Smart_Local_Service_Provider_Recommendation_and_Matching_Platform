import type { Booking } from '../../api/bookingApi'
import type { ServiceRequestStatus } from '../../api/serviceRequestApi'
import { statusOptions, type RowFilter } from './tableFilters'

export const BOOKING_STATUS_OPTIONS = statusOptions(['Accepted', 'InProgress', 'Completed', 'Cancelled'])
export const PAYMENT_STATUS_OPTIONS = statusOptions(['Unpaid', 'Paid'])

const REQUEST_STATUSES: ServiceRequestStatus[] = ['Matching', 'NoProviderFound', 'Booked', 'Cancelled', 'Expired']
export const REQUEST_STATUS_OPTIONS = statusOptions(REQUEST_STATUSES)

export function describeService(item: { categoryName: string; serviceName: string }): string {
  return `${item.categoryName} ${item.serviceName}`
}

export const bookingFilters = {
  service: { key: 'service', label: 'Service', type: 'text', getValue: describeService },
  customer: { key: 'customer', label: 'Customer', type: 'text', getValue: (booking) => booking.customerName },
  provider: {
    key: 'provider',
    label: 'Provider',
    type: 'text',
    getValue: (booking) => booking.providerBusinessName,
  },
  address: { key: 'address', label: 'Address', type: 'text', getValue: (booking) => booking.address },
  slot: { key: 'slot', label: 'Slot', type: 'dateRange', getValue: (booking) => booking.slotStart },
  status: {
    key: 'status',
    label: 'Status',
    type: 'select',
    options: BOOKING_STATUS_OPTIONS,
    getValue: (booking) => booking.status,
  },
  payment: {
    key: 'paymentStatus',
    label: 'Payment',
    type: 'select',
    options: PAYMENT_STATUS_OPTIONS,
    getValue: (booking) => (booking.status === 'Completed' ? booking.paymentStatus : null),
  },
} satisfies Record<string, RowFilter<Booking>>
