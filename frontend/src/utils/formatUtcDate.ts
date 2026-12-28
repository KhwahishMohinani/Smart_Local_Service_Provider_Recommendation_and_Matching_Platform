export function parseUtcDate(value: string): Date {
  const hasZone = /(Z|[+-]\d{2}:\d{2})$/.test(value)
  return new Date(hasZone ? value : `${value}Z`)
}