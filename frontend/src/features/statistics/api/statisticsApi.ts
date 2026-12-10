import { apiRequest } from '../../../shared/api/apiClient'
import { vehicleApi } from '../../vehicle/vehicleApi'
import type { StatisticsDashboardDto } from '../../../shared/types/contracts'
import type { StatisticsGroupBy } from '../../../shared/types/enums'
import type { OwnerVehicleDto } from '../../vehicle/vehicleApi'

export interface OwnerStatisticsFilter {
    fromDate: string
    toDate: string
    groupBy?: StatisticsGroupBy
    vehicleId?: string
}

export interface AdminStatisticsFilter {
    fromDate: string
    toDate: string
    groupBy?: StatisticsGroupBy
    vehicleId?: string
    ownerId?: string
}

async function readData<T>(path: string, signal?: AbortSignal): Promise<T> {
    const result = await apiRequest<T>(path, { signal })

    if (result.data == null) {
        throw new Error('Máy chủ chưa trả dữ liệu.')
    }

    return result.data
}

function queryString(filter: OwnerStatisticsFilter | AdminStatisticsFilter): string {
    const params = new URLSearchParams()

    params.set('fromDate', filter.fromDate)
    params.set('toDate', filter.toDate)

    if (filter.groupBy) params.set('groupBy', filter.groupBy)
    if (filter.vehicleId) params.set('vehicleId', filter.vehicleId)
    if ('ownerId' in filter && filter.ownerId) {
        params.set('ownerId', filter.ownerId)
    }

    return `?${params.toString()}`
}

async function listAllOwnerVehicles(signal: AbortSignal): Promise<OwnerVehicleDto[]> {
    const pageSize = 50

    const firstPage = await vehicleApi.list(
        'owner',
        `?page=1&pageSize=${pageSize}`,
        signal,
    )

    const vehicles = [...firstPage.items]

    for (let page = 2; page <= firstPage.totalPages; page += 1) {
        const result = await vehicleApi.list(
            'owner',
            `?page=${page}&pageSize=${pageSize}`,
            signal,
        )

        vehicles.push(...result.items)
    }

    return vehicles
}

export const statisticsApi = {
    ownerDashboard: (
        filter: OwnerStatisticsFilter,
        signal?: AbortSignal,
    ) =>
        readData<StatisticsDashboardDto>(
            `/owner/statistics/dashboard${queryString(filter)}`,
            signal,
        ),

    adminDashboard: (
        filter: AdminStatisticsFilter,
        signal?: AbortSignal,
    ) =>
        readData<StatisticsDashboardDto>(
            `/admin/statistics/dashboard${queryString(filter)}`,
            signal,
        ),

    ownerVehicles: listAllOwnerVehicles,
}
