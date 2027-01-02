export interface PostalAddress {
  country: string
  state: string
  city: string
  pinCode: string
  area: string
  road: string
  building: string
  landmark: string
}

export const DEFAULT_COUNTRY = 'India'

export const INDIAN_STATES = [
  'Andaman and Nicobar Islands',
  'Andhra Pradesh',
  'Arunachal Pradesh',
  'Assam',
  'Bihar',
  'Chandigarh',
  'Chhattisgarh',
  'Dadra and Nagar Haveli and Daman and Diu',
  'Delhi',
  'Goa',
  'Gujarat',
  'Haryana',
  'Himachal Pradesh',
  'Jammu and Kashmir',
  'Jharkhand',
  'Karnataka',
  'Kerala',
  'Ladakh',
  'Lakshadweep',
  'Madhya Pradesh',
  'Maharashtra',
  'Manipur',
  'Meghalaya',
  'Mizoram',
  'Nagaland',
  'Odisha',
  'Puducherry',
  'Punjab',
  'Rajasthan',
  'Sikkim',
  'Tamil Nadu',
  'Telangana',
  'Tripura',
  'Uttar Pradesh',
  'Uttarakhand',
  'West Bengal',
] as const

export const EMPTY_POSTAL_ADDRESS: PostalAddress = {
  country: DEFAULT_COUNTRY,
  state: '',
  city: '',
  pinCode: '',
  area: '',
  road: '',
  building: '',
  landmark: '',
}

export function toPostalAddress(address: Partial<PostalAddress> | null | undefined): PostalAddress {
  return {
    country: DEFAULT_COUNTRY,
    state: address?.state?.trim() ?? '',
    city: address?.city?.trim() ?? '',
    pinCode: address?.pinCode?.trim() ?? '',
    area: address?.area?.trim() ?? '',
    road: address?.road?.trim() ?? '',
    building: address?.building?.trim() ?? '',
    landmark: address?.landmark?.trim() ?? '',
  }
}

export function isCompletePostalAddress(address: PostalAddress): boolean {
  return Boolean(
    address.state.trim() &&
      address.city.trim() &&
      isValidPinCode(address.pinCode) &&
      address.area.trim() &&
      address.building.trim(),
  )
}

export function isBlankPostalAddress(address: PostalAddress): boolean {
  return !(
    address.state.trim() ||
    address.city.trim() ||
    address.pinCode.trim() ||
    address.area.trim() ||
    address.road.trim() ||
    address.building.trim() ||
    address.landmark.trim()
  )
}

export function isValidPinCode(pinCode: string): boolean {
  return /^[1-9][0-9]{5}$/.test(pinCode.trim())
}

function formatLandmark(landmark: string): string {
  const trimmed = landmark.trim()
  if (!trimmed) {
    return ''
  }

  return /^near(?:\s|,|$)/i.test(trimmed) ? trimmed : `Near ${trimmed}`
}

export function formatPostalAddress(address: PostalAddress): string {
  const parts = [
    address.building.trim(),
    address.road.trim(),
    address.area.trim(),
    formatLandmark(address.landmark),
    address.city.trim(),
    `${address.state.trim()} ${address.pinCode.trim()}`.trim(),
    address.country.trim() || DEFAULT_COUNTRY,
  ]
  return parts.filter(Boolean).join(', ')
}

export function postalAddressesEqual(left: PostalAddress, right: PostalAddress): boolean {
  return (
    left.country.trim().toLowerCase() === right.country.trim().toLowerCase() &&
    left.state.trim().toLowerCase() === right.state.trim().toLowerCase() &&
    left.city.trim().toLowerCase() === right.city.trim().toLowerCase() &&
    left.pinCode.trim() === right.pinCode.trim() &&
    left.area.trim().toLowerCase() === right.area.trim().toLowerCase() &&
    left.road.trim().toLowerCase() === right.road.trim().toLowerCase() &&
    left.building.trim().toLowerCase() === right.building.trim().toLowerCase() &&
    left.landmark.trim().toLowerCase() === right.landmark.trim().toLowerCase()
  )
}
