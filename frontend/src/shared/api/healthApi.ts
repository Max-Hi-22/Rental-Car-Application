import { apiRequest } from './apiClient'

export interface HealthDto {
  service: string
  status: string
  timestamp: string
}

export function getHealth() {
  return apiRequest<HealthDto>('/health')
}