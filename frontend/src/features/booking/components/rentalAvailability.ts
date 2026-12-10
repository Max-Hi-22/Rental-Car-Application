import { formatDateTime } from '../../../shared/utils/format'
import type { VehicleAvailabilityDto } from '../../vehicle/vehicleApi'

export const unavailableText = 'Xe hiện không khả dụng. Vui lòng chọn xe khác hoặc đổi thời gian thuê.'

export function rentalAvailabilityMessage(availability: VehicleAvailabilityDto): string {
  if (availability.isAvailable) return ''
  if (!availability.intervals.length) return unavailableText
  const intervals = availability.intervals.map(({ startAt, endAt }) => {
    // The server sends MaxValue when a safety block or unresolved trip has no known end.
    const end = endAt.startsWith('9999-') ? 'chưa xác định thời điểm kết thúc' : formatDateTime(endAt)
    return `${formatDateTime(startAt)} – ${end}`
  })
  return `Khung giờ đã chọn bị trùng với lịch bận của xe: ${intervals.join('; ')}. Vui lòng chọn thời gian khác.`
}
