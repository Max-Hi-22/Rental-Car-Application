import { apiErrorMessage } from './errorMessages'
import type { ApiError, ApiResponse } from '../types/api'
import { accessToken, clearSession } from './sessionStore'

export class ApiClientError extends Error {
  public readonly status: number
  public readonly errors: ApiError[]
  public readonly traceId: string | undefined

  constructor(
    _message: string,
    status: number,
    errors: ApiError[] = [],
    traceId?: string,
    endpoint = '',
  ) {
    super(status >= 200 && status < 300 && !errors.length ? 'Phản hồi từ máy chủ không hợp lệ. Vui lòng thử lại.' : apiErrorMessage(status, errors, endpoint))

    this.name = 'ApiClientError'
    this.status = status
    this.errors = errors
    this.traceId = traceId
  }
}

export async function apiRequest<T>(
  endpoint: string,
  options: RequestInit = {},
): Promise<ApiResponse<T>> {
  const headers = new Headers(options.headers)

  headers.set('Accept', 'application/json')
  const token = await accessToken()
  if (token && !headers.has('Authorization')) headers.set('Authorization', `Bearer ${token}`)

  if (
    typeof options.body === 'string' &&
    !headers.has('Content-Type')
  ) {
    headers.set('Content-Type', 'application/json')
  }

  let response: Response
  try {
    response = await fetch(`/api/v1${endpoint}`, {
      ...options,
      credentials: 'same-origin',
      headers,
    })
  } catch (error) {
    if (options.signal?.aborted) throw error
    throw new Error(
      'Không thể kết nối máy chủ. Vui lòng kiểm tra mạng và thử lại.',
      { cause: error },
    )
  }

  if (response.status === 401 && token) clearSession(token)

  let result: ApiResponse<T>

  try {
    result = await response.json()
  } catch {
    throw new ApiClientError(
      'Phản hồi từ máy chủ không hợp lệ.',
      response.status,
    )
  }

  if (!response.ok || result.success !== true) {
    throw new ApiClientError(
      result.message,
      response.status,
      result.errors ?? [],
      result.traceId,
      endpoint,
    )
  }

  return result
}