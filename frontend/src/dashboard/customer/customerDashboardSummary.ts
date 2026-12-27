import type { Booking } from '../../api/bookingApi'
import type { CatalogueService, ServiceCategory } from '../../api/catalogueApi'
import type { ServiceRequest } from '../../api/serviceRequestApi'
import { isChangeableRequest } from '../../customers/formatServiceRequest'
import { byLatestSlot, findNextBooking, isCompleted, isUpcoming, sumPrices } from '../bookingSummary'

const RECENT_SERVICE_LIMIT = 4

export interface CategoryTile {
  id: number
  name: string
  description: string
  startingPrice: number
}

export function summariseCustomerActivity(requests: ServiceRequest[], bookings: Booking[]) {
  const completedBookings = bookings.filter(isCompleted).sort(byLatestSlot)

  return {
    hasHistory: requests.length > 0 || bookings.length > 0,
    activeRequests: requests.filter((request) => isChangeableRequest(request.status)),
    upcomingCount: bookings.filter(isUpcoming).length,
    nextBooking: findNextBooking(bookings),
    completedCount: completedBookings.length,
    totalSpent: sumPrices(completedBookings.filter((booking) => booking.paymentStatus === 'Paid')),
    bookingToRate: completedBookings.find((booking) => booking.canRate) ?? null,
    recentServices: completedBookings.slice(0, RECENT_SERVICE_LIMIT),
  }
}

export function buildCategoryTiles(categories: ServiceCategory[], services: CatalogueService[]): CategoryTile[] {
  return categories.flatMap((category) => {
    const prices = services.filter((service) => service.categoryId === category.id).map((service) => service.customerPrice)
    if (prices.length === 0) {
      return []
    }

    return [
      {
        id: category.id,
        name: category.name,
        description: category.description,
        startingPrice: Math.min(...prices),
      },
    ]
  })
}
