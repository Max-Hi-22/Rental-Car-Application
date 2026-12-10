import { apiRequest, ApiClientError } from '../../shared/api/apiClient'
import type { PagedDto } from '../../shared/types/api'
import type { VehicleSummaryDto, VehicleUpsertRequest, VehicleDocumentDto, UnavailablePeriodDto, ReviewDto, PromotionSummaryDto } from '../../shared/types/contracts'
import type { ApprovalStatus, ListingStatus, FuelType } from '../../shared/types/enums'
export interface VehicleImageDto { imageId: string; fileId: string; isPrimary: boolean; sortOrder: number; url: string; version: string }
export interface OwnerVehicleDto { vehicleId: string; vehicleIdentityId: string; ownerId: string; information: VehicleUpsertRequest; approvalStatus: ApprovalStatus; listingStatus: ListingStatus; approvalReason: string | null; priceVersion: number; images: VehicleImageDto[]; documents: VehicleDocumentDto[]; version: string; submissionIssues: string[] }
export interface VehicleDetailDto { summary: VehicleSummaryDto; fuelType: FuelType; description: string; images: VehicleImageDto[]; ownerDisplayName: string }
export interface VehicleAvailabilityDto { isAvailable: boolean; reasonCode: string | null; blockedUntilAt: string | null; intervals: {startAt:string;endAt:string;kind:string}[] }
export type VehicleView = 'owner' | 'admin'
export async function vehicleRequest<T>(path: string, options: RequestInit = {}): Promise<T> {
  const result = await apiRequest<T>(path, options)
  if (result.data === null) throw new Error('Máy chủ không trả dữ liệu.')
  return result.data
}
export function queryString(values: Record<string, string | number | undefined>): string {
  const search = new URLSearchParams()
  for (const [key, value] of Object.entries(values)) if (value !== undefined && value !== '') search.set(key, String(value))
  return `?${search.toString()}`
}
export const jsonBody = (method: string, body?: unknown): RequestInit => ({ method, ...(body === undefined ? {} : { body: JSON.stringify(body) }) })
export const vehicleApi = {
  searchOptions: async (signal: AbortSignal) => {
    try {
      return await vehicleRequest<{ brands: string[]; maxDailyRate: number; maxHourlyRate: number; provinceCodes: string[] }>('/vehicles/search-options', { signal })
    } catch (error) {
      if (error instanceof ApiClientError && error.status === 404)
        throw new Error('Không tìm thấy API hãng xe (HTTP 404). Hãy kiểm tra phiên bản Backend đang chạy.', { cause: error })
      throw error
    }
  },
  search: async (query: string, signal: AbortSignal) => {
    try {
      return await vehicleRequest<PagedDto<VehicleSummaryDto>>(`/vehicles${query}`, { signal })
    } catch (error) {
      if (error instanceof ApiClientError && error.errors.some(item => item.code === 'INVALID_SORT'))
        throw new Error(`Kiểu sắp xếp không được Backend chấp nhận (INVALID_SORT). Hãy kiểm tra phiên bản Backend và khởi động lại.${error.traceId ? ` Mã tra cứu: ${error.traceId}` : ''}`, { cause: error })
      throw error
    }
  },
  detail: (id: string, signal: AbortSignal) => vehicleRequest<VehicleDetailDto>(`/vehicles/${id}`, { signal }),
  reviews: (id: string, page: number, signal: AbortSignal) => vehicleRequest<PagedDto<ReviewDto>>(`/vehicles/${id}/reviews?page=${page}`, { signal }),
  availability: (id: string, start: string, end: string, signal?: AbortSignal) => vehicleRequest<VehicleAvailabilityDto>(`/vehicles/${id}/availability${queryString({scheduledStartAt:start,scheduledEndAt:end})}`, { signal }),
  promotions: (id: string, start: string, end: string) => vehicleRequest<PromotionSummaryDto[]>(`/promotions/eligible${queryString({vehicleId:id,scheduledStartAt:start,scheduledEndAt:end})}`),
  list: (view: VehicleView, query: string, signal: AbortSignal) => vehicleRequest<PagedDto<OwnerVehicleDto>>(`/${view}/vehicles${query}`, { signal }),
  privateDetail: (view: VehicleView, id: string, signal: AbortSignal) => vehicleRequest<OwnerVehicleDto>(`/${view}/vehicles/${id}`, { signal }),
  save: (id: string | undefined, data: VehicleUpsertRequest) => vehicleRequest<OwnerVehicleDto>(`/owner/vehicles${id ? `/${id}` : ''}`, jsonBody(id ? 'PATCH' : 'POST',data)),
  action: (view:VehicleView,id:string,action:string,body?:unknown) => vehicleRequest<OwnerVehicleDto>(`/${view}/vehicles/${id}${action==='delete'?'':`/${action}`}`,jsonBody(action==='delete'?'DELETE':'POST',body)),
  periods: (id:string,signal:AbortSignal) => vehicleRequest<UnavailablePeriodDto[]>(`/owner/vehicles/${id}/unavailable-periods`,{signal}),
}

// When Account integrates JWT, route this fetch through its authenticated binary transport.
export async function downloadPrivateVehicleFile(url: string, filename: string): Promise<void> {
  if (!url.startsWith('/api/v1/owner/vehicles/')) throw new Error('Đường dẫn không hợp lệ.')
  const response = await fetch(url, { credentials: 'same-origin' })
  if (!response.ok) throw new Error(`Không thể tải tệp (${response.status}). Cần phiên xác thực hợp lệ.`)
  const objectUrl = URL.createObjectURL(await response.blob())
  const link = document.createElement('a')
  link.href = objectUrl
  link.download = filename
  document.body.appendChild(link)
  link.click()
  link.remove()
  window.setTimeout(() => URL.revokeObjectURL(objectUrl), 1000)
}
