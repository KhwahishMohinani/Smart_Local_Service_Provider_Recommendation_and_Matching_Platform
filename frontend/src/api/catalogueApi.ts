import { sendJson } from './http'

export interface ServiceCategory {
  id: number
  name: string
  description: string
  isActive: boolean
}

export interface CatalogueService {
  id: number
  name: string
  description: string
  categoryId: number
  categoryName: string
  isActive: boolean
  customerPrice: number
  kitDeduction: number
  commissionPercent: number
  commissionAmount: number
  partnerTakeHome: number
}

export interface CatalogueServiceRequest {
  categoryId: number
  name: string
  description: string
  customerPrice: number
  kitDeduction: number
}

export function getCatalogueCategories(token: string): Promise<ServiceCategory[]> {
  return sendJson('/api/catalogue/categories', { token })
}

export function getCatalogueServices(token: string): Promise<CatalogueService[]> {
  return sendJson('/api/catalogue/services', { token })
}

export function getAdminCatalogueCategories(token: string): Promise<ServiceCategory[]> {
  return sendJson('/api/admin/catalogue/categories', { token })
}

export function getAdminCatalogueServices(token: string): Promise<CatalogueService[]> {
  return sendJson('/api/admin/catalogue/services', { token })
}

export function createCatalogueCategory(
  token: string,
  request: { name: string; description: string },
): Promise<ServiceCategory> {
  return sendJson('/api/admin/catalogue/categories', { method: 'POST', token, body: request })
}

export function createCatalogueService(
  token: string,
  request: CatalogueServiceRequest,
): Promise<CatalogueService> {
  return sendJson('/api/admin/catalogue/services', { method: 'POST', token, body: request })
}

export function updateCatalogueService(
  token: string,
  serviceId: number,
  request: CatalogueServiceRequest,
): Promise<CatalogueService> {
  return sendJson(`/api/admin/catalogue/services/${serviceId}`, { method: 'PUT', token, body: request })
}

export function deleteCatalogueService(token: string, serviceId: number): Promise<void> {
  return sendJson(`/api/admin/catalogue/services/${serviceId}`, { method: 'DELETE', token })
}
