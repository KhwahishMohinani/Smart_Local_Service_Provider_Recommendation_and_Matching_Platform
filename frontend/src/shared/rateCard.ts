/** Mirrors RateCardCalculator in the backend. */
export const COMMISSION_PERCENT = 20

export function calculatePartnerTakeHome(price: number): number {
  const priceInPaise = Math.round(price * 100)
  const commissionInPaise = Math.round((priceInPaise * COMMISSION_PERCENT) / 100)
  return (priceInPaise - commissionInPaise) / 100
}
