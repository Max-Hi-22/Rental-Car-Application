
import { useCallback, useState } from 'react'
import { ErrorState } from '../../../shared/components/ErrorState'
import { LoadingState } from '../../../shared/components/LoadingState'
import { EmptyState } from '../../../shared/components/EmptyState'
import type { StatisticsDashboardDto } from '../../../shared/types/contracts'
import type { StatisticsGroupBy } from '../../../shared/types/enums'
import { statisticsApi } from '../api/statisticsApi'
import type { OwnerStatisticsFilter } from '../api/statisticsApi'
import type { OwnerVehicleDto } from '../../vehicle/vehicleApi'
import { useLoad } from '../../booking/components/useBookingLoad'

function vietnamDate(offsetDays = 0): string {
    const parts = new Intl.DateTimeFormat('en', {
        timeZone: 'Asia/Ho_Chi_Minh',
        year: 'numeric',
        month: '2-digit',
        day: '2-digit',
    }).formatToParts(new Date())

    const values = Object.fromEntries(parts.map(part => [part.type, part.value]))
    const date = new Date(Date.UTC(
        Number(values.year),
        Number(values.month) - 1,
        Number(values.day) + offsetDays,
    ))

    return date.toISOString().slice(0, 10)
}

const initialFilter: OwnerStatisticsFilter = {
    fromDate: vietnamDate(-29),
    toDate: vietnamDate(),
    groupBy: 'DAY',
}

const metricDefinitions = [
    { key: 'bookingRequestCount', label: 'Yêu cầu thuê xe' },
    { key: 'confirmedBookingCount', label: 'Đã xác nhận' },
    { key: 'completedBookingCount', label: 'Đã hoàn thành' },
    { key: 'cancelledBookingCount', label: 'Đã hủy' },
    { key: 'rejectedBookingCount', label: 'Bị từ chối' },
    { key: 'expiredBookingCount', label: 'Hết hạn' },
    { key: 'noShowCount', label: 'Không đến nhận xe' },
] as const

const statusLabels: Record<string, string> = {
    PENDING: 'Chờ xử lý',
    ACCEPTED: 'Đã chấp nhận',
    CONFIRMED: 'Đã xác nhận',
    IN_PROGRESS: 'Đang thuê',
    COMPLETED: 'Đã hoàn thành',
    REJECTED: 'Bị từ chối',
    CANCELLED: 'Đã hủy',
    EXPIRED: 'Hết hạn',
}

function MetricCard({ label, value }: { label: string; value: number | null }) {
    return (
        <article className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
            <p className="text-sm text-slate-500">{label}</p>
            <p className="mt-2 text-3xl font-bold text-slate-900">
                {value == null ? '—' : value.toLocaleString('vi-VN')}
            </p>
        </article>
    )
}

export function OwnerStatisticsPage() {
    const [fromDate, setFromDate] = useState(initialFilter.fromDate)
    const [toDate, setToDate] = useState(initialFilter.toDate)
    const [groupBy, setGroupBy] = useState<StatisticsGroupBy>('DAY')
    const [vehicleId, setVehicleId] = useState('')
    const [filters, setFilters] = useState<OwnerStatisticsFilter>(initialFilter)
    const [filterError, setFilterError] = useState('')

    const loadDashboard = useCallback(
        (signal: AbortSignal) => statisticsApi.ownerDashboard(filters, signal),
        [filters],
    )

    const loadVehicles = useCallback(
        (signal: AbortSignal) => statisticsApi.ownerVehicles(signal),
        [],
    )

    const dashboardState = useLoad<StatisticsDashboardDto>(loadDashboard)
    const vehicleState = useLoad<OwnerVehicleDto[]>(loadVehicles)

    function applyFilters(event: React.FormEvent<HTMLFormElement>) {
        event.preventDefault()

        if (!fromDate || !toDate) {
            setFilterError('Vui lòng chọn đầy đủ ngày bắt đầu và ngày kết thúc.')
            return
        }

        if (fromDate > toDate) {
            setFilterError('Ngày bắt đầu không được sau ngày kết thúc.')
            return
        }

        setFilterError('')
        setFilters({
            fromDate,
            toDate,
            groupBy,
            vehicleId: vehicleId || undefined,
        })
    }

    const metrics = dashboardState.data?.metrics

    return (
        <main className="mx-auto max-w-7xl space-y-6 p-6">
            <header>
                <h1 className="text-2xl font-bold text-slate-900">
                    Thống kê hoạt động cho thuê xe
                </h1>
                <p className="mt-1 text-sm text-slate-500">
                    Theo dõi tình hình kinh doanh và các yêu cầu thuê xe của bạn.
                </p>
            </header>

            <form
                onSubmit={applyFilters}
                className="grid gap-4 rounded-xl border border-slate-200 bg-white p-5 shadow-sm sm:grid-cols-2 lg:grid-cols-4"
            >
                <label className="text-sm font-medium text-slate-700">
                    Từ ngày
                    <input
                        className="mt-1 w-full rounded-lg border border-slate-300 p-2"
                        type="date"
                        value={fromDate}
                        onChange={event => setFromDate(event.target.value)}
                        required
                    />
                </label>

                <label className="text-sm font-medium text-slate-700">
                    Đến ngày
                    <input
                        className="mt-1 w-full rounded-lg border border-slate-300 p-2"
                        type="date"
                        value={toDate}
                        onChange={event => setToDate(event.target.value)}
                        required
                    />
                </label>

                <label className="text-sm font-medium text-slate-700">
                    Nhóm theo
                    <select
                        className="mt-1 w-full rounded-lg border border-slate-300 p-2"
                        value={groupBy}
                        onChange={event => setGroupBy(event.target.value as StatisticsGroupBy)}
                    >
                        <option value="DAY">Ngày</option>
                        <option value="MONTH">Tháng</option>
                        <option value="YEAR">Năm</option>
                    </select>
                </label>

                <label className="text-sm font-medium text-slate-700">
                    Xe
                    <select
                        className="mt-1 w-full rounded-lg border border-slate-300 p-2"
                        value={vehicleId}
                        onChange={event => setVehicleId(event.target.value)}
                    >
                        <option value="">Tất cả xe</option>
                        {vehicleState.data?.map(vehicle => (
                            <option key={vehicle.vehicleId} value={vehicle.vehicleId}>
                                {vehicle.information.brand} {vehicle.information.model} - {vehicle.information.licensePlate}
                            </option>
                        ))}
                    </select>
                </label>

                <div className="sm:col-span-2 lg:col-span-4">
                    <button
                        type="submit"
                        className="rounded-lg bg-blue-700 px-5 py-2 font-medium text-white hover:bg-blue-800"
                    >
                        Áp dụng bộ lọc
                    </button>
                </div>
            </form>

            {filterError && <ErrorState message={filterError} />}
            {vehicleState.error && <ErrorState message={vehicleState.error} />}
            {dashboardState.error && <ErrorState message={dashboardState.error} />}

            {(dashboardState.loading || vehicleState.loading) && (
                <LoadingState message="Đang tải dữ liệu thống kê..." />
            )}

            {metrics && (
                <>
                    <section>
                        <h2 className="mb-3 text-lg font-semibold text-slate-900">
                            Tổng quan Booking
                        </h2>

                        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
                            {metricDefinitions.map(metric => (
                                <MetricCard
                                    key={metric.key}
                                    label={metric.label}
                                    value={metrics[metric.key]}
                                />
                            ))}
                        </div>
                    </section>

                    <section className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
                        <h2 className="mb-4 text-lg font-semibold text-slate-900">
                            Phân bố trạng thái Booking
                        </h2>

                        {metrics.bookingStatusCounts &&
                            Object.keys(metrics.bookingStatusCounts).length > 0 ? (
                            <div className="divide-y divide-slate-100">
                                {Object.entries(metrics.bookingStatusCounts).map(([status, count]) => (
                                    <div
                                        key={status}
                                        className="flex justify-between gap-4 py-3"
                                    >
                                        <span className="text-slate-600">
                                            {statusLabels[status] ?? status}
                                        </span>
                                        <span className="font-semibold text-slate-900">
                                            {count.toLocaleString('vi-VN')}
                                        </span>
                                    </div>
                                ))}
                            </div>
                        ) : (
                            <EmptyState message="Chưa có dữ liệu trạng thái Booking." />
                        )}
                    </section>

                    <p className="text-xs text-slate-500">
                        Thời điểm tạo báo cáo: {new Date(dashboardState.data!.generatedAt).toLocaleString('vi-VN', { timeZone: 'Asia/Ho_Chi_Minh' })}
                    </p>
                </>
            )}
        </main>
    )
}
