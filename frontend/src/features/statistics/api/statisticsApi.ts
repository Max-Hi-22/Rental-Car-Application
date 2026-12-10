import { apiErrorMessage } from '../../../shared/api/errorMessages'
import { apiRequest } from '../../../shared/api/apiClient'
import { accessToken, clearSession } from '../../../shared/api/sessionStore'
import type { StatisticsReportDto, StatisticsDashboardDto } from '../../../shared/types/contracts'
import type { StatisticsGroupBy } from '../../../shared/types/enums'

export type StatisticsArea = 'owner' | 'admin'
export interface OwnerStatisticsFilter {
  fromDate: string
  toDate: string
  groupBy?: StatisticsGroupBy
  vehicleId?: string
  ownerId?: string
}
export interface FilterOptions {
  vehicles: { vehicleId: string; ownerId: string; label: string }[]
  owners: { ownerId: string; label: string }[]
}
async function readData<T>(path: string, signal?: AbortSignal): Promise<T> {
  const result = await apiRequest<T>(path, { signal })
  if (result.data == null) throw new Error('Máy chủ chưa trả dữ liệu.')
  return result.data
}
function queryString(filter: OwnerStatisticsFilter): string {
  const params = new URLSearchParams()
  for (const [key, value] of Object.entries(filter)) if (value) params.set(key, value)
  return `?${params.toString()}`
}
export const statisticsApi = {
  ownerDashboard: (filter: OwnerStatisticsFilter, signal?: AbortSignal) => readData<StatisticsDashboardDto>(`/owner/statistics/dashboard${queryString(filter)}`, signal),
  overview: (area: StatisticsArea, filter: OwnerStatisticsFilter, signal?: AbortSignal) => readData<StatisticsDashboardDto>(`/${area}/statistics/overview${queryString(filter)}`, signal),
  report: (area: StatisticsArea, filter: OwnerStatisticsFilter, signal?: AbortSignal) => readData<StatisticsReportDto>(`/${area}/statistics/bookings${queryString(filter)}`, signal),
  options: (area: StatisticsArea, signal?: AbortSignal) => readData<FilterOptions>(`/${area}/statistics/options`, signal),
  export: async (area: StatisticsArea, filter: OwnerStatisticsFilter, format: 'csv' | 'xlsx') => {
    const token = await accessToken()
    if (!token) throw new Error('Vui lòng đăng nhập lại.')
    const response = await fetch(`/api/v1/${area}/statistics/bookings/export${queryString(filter)}&format=${format}`, { credentials: 'same-origin', headers: { Authorization: `Bearer ${token}` } })
    if (response.status === 401) clearSession(token)
    if (!response.ok) {
      const result = await response.json().catch(() => null)
      throw new Error(apiErrorMessage(response.status, result?.errors ?? []))
    }
    const url = URL.createObjectURL(await response.blob())
    const a = document.createElement('a')
    a.href = url; a.download = `MRcar-bookings-${filter.fromDate}-${filter.toDate}.${format}`
    document.body.appendChild(a); a.click(); a.remove()
    window.setTimeout(() => URL.revokeObjectURL(url), 1000)
  },
}
