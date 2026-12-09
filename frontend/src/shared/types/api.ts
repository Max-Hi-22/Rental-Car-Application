export interface ApiError {
  code: string
  field: string | null
  message: string
}

export interface ApiResponse<T> {
  success: boolean
  message: string
  data: T | null
  errors: ApiError[]
  traceId: string
}

export interface PagedDto<T> {
  items: T[]
  page: number
  pageSize: number
  totalItems: number
  totalPages: number
}