import { sendJson } from './http'

export interface WorkingHoursRange {
  dayOfWeek: string
  startTime: string
  endTime: string
}

export interface TimeOff {
  id: number
  startsAt: string
  endsAt: string
  reason: string
}

export interface ProviderAvailability {
  workingHours: WorkingHoursRange[]
  timeOff: TimeOff[]
}

export function getOwnAvailability(token: string): Promise<ProviderAvailability> {
  return sendJson('/api/providers/me/availability', { token })
}

export function saveOwnWorkingHours(token: string, workingHours: WorkingHoursRange[]): Promise<ProviderAvailability> {
  return sendJson('/api/providers/me/availability/working-hours', {
    method: 'PUT',
    token,
    body: { workingHours },
  })
}

export function addOwnTimeOff(
  token: string,
  request: { startsAt: string; endsAt: string; reason: string },
): Promise<ProviderAvailability> {
  return sendJson('/api/providers/me/availability/time-off', { method: 'POST', token, body: request })
}

export function removeOwnTimeOff(token: string, timeOffId: number): Promise<ProviderAvailability> {
  return sendJson(`/api/providers/me/availability/time-off/${timeOffId}`, { method: 'DELETE', token })
}
