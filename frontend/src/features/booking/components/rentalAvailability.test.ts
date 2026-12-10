import { describe, expect, it } from 'vitest'
import { rentalAvailabilityMessage, unavailableText } from './rentalAvailability'
import type { VehicleAvailabilityDto } from '../../vehicle/vehicleApi'

const blocked: VehicleAvailabilityDto = {
  isAvailable: false, reasonCode: 'VEHICLE_SCHEDULE_CONFLICT', blockedUntilAt: '2026-12-10T11:00:00Z',
  intervals: [{ startAt: '2026-12-10T01:00:00Z', endAt: '2026-12-10T11:00:00Z', kind: 'UNAVAILABLE' }],
}

describe('rental availability', () => {
  it('displays server-provided effective bounds in Vietnam time without adding buffer twice', () => {
    const message = rentalAvailabilityMessage(blocked)
    expect(message).toContain('08:00')
    expect(message).toContain('18:00')
    expect(message).not.toContain('120 phút')
    expect(message).toContain('Vui lòng chọn thời gian khác.')
    expect(message).not.toContain('20:00')
  })
  it('does not classify an ineligible vehicle with no intervals as a collision', () => {
    expect(rentalAvailabilityMessage({ ...blocked, intervals: [], reasonCode: 'VEHICLE_UNAVAILABLE' })).toBe(unavailableText)
  })
  it('does not show a conflict for an available period', () => {
    expect(rentalAvailabilityMessage({ ...blocked, isAvailable: true, intervals: [] })).toBe('')
  })
  it('shows every effective blocking interval', () => {
    const message = rentalAvailabilityMessage({ ...blocked, intervals: [...blocked.intervals, { startAt: '2026-12-11T03:00:00Z', endAt: '2026-12-11T08:00:00Z', kind: 'UNAVAILABLE' }] })
    expect(message).toContain('10/12/2026')
    expect(message).toContain('11/12/2026')
  })
  it('displays an indefinite safety hold without exposing the sentinel year', () => {
    const message = rentalAvailabilityMessage({ ...blocked, intervals: [{ ...blocked.intervals[0], endAt: '9999-12-31T23:59:59.9999999+00:00' }] })
    expect(message).toContain('chưa xác định thời điểm kết thúc')
    expect(message).not.toContain('9999')
  })
})
