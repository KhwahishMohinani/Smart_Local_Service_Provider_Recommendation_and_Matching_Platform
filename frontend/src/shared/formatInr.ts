export function formatInr(amount: number): string {
  return amount.toLocaleString('en-IN', { minimumFractionDigits: 0, maximumFractionDigits: 2 })
}

export function formatRupees(amount: number): string {
  const roundedAmount = Math.round(amount * 100) / 100
  const fractionDigits = Number.isInteger(roundedAmount) ? 0 : 2
  return `₹${roundedAmount.toLocaleString('en-IN', { minimumFractionDigits: fractionDigits, maximumFractionDigits: 2 })}`
}
