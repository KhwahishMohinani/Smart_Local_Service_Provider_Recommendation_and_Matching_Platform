import type { Location } from 'react-router-dom'

export function resolveReturnPath(from: Location | undefined): string {
  const pathname = from?.pathname
  if (!pathname || !pathname.startsWith('/') || pathname.startsWith('//')) {
    return '/dashboard'
  }

  return `${pathname}${from.search ?? ''}${from.hash ?? ''}`
}