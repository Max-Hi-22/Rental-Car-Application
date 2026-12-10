import { ApiClientError } from '../../../shared/api/apiClient'

export function accountError(error: unknown, fallback = 'Yêu cầu thất bại.'): string {
  if (error instanceof ApiClientError) {
    return error.message
  }
  return error instanceof Error ? error.message : fallback
}
