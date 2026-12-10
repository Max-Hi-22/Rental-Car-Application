import { describe, expect, it } from 'vitest'
import { calendarDays, calendarLabel, calendarValue, monthShift, vietnamNow, earliestPickup, rentalPeriodError, rentalSearchParams, readRentalSearchParams, calendarLowerBound, calendarInitialValue } from './vehicleSearchCalendar'

describe('vehicle search calendar', () => {
  it('uses Vietnam time regardless of browser timezone', () => expect(vietnamNow(new Date('2026-12-09T17:30:00Z'))).toBe('2026-12-10T00:30'))
  it('starts the calendar on Monday and handles leap years', () => {
    const days = calendarDays('2028-02')
    expect(days).toHaveLength(42)
    expect(days[0]).toBe('2028-01-31')
    expect(days).toContain('2028-02-29')
  })
  it('navigates across year boundaries', () => {
    expect(monthShift('2026-12', 1)).toBe('2027-01')
    expect(monthShift('2027-01', -1)).toBe('2026-12')
  })
  it('formats in Vietnamese day/month/year and 24h time', () => expect(calendarLabel('2026-12-10T18:05')).toBe('18:05, 10/12/2026'))
  it('matches the existing rental window rules', () => {
    const now = new Date('2026-12-09T17:30:25Z')
    expect(earliestPickup(now)).toBe('2026-12-10T00:46')
    expect(rentalPeriodError('2026-12-10T00:45','2026-12-10T03:00',now)).not.toBeNull()
    expect(rentalPeriodError('2026-12-10T00:46','2026-12-10T02:45',now)).not.toBeNull()
    expect(rentalPeriodError('2026-12-10T00:46','2026-12-10T02:46',now)).toBeNull()
    expect(rentalPeriodError('2026-12-10T00:46','2027-01-10T00:46',now)).not.toBeNull()
  })
  it('validates clock and date values', () => {
    expect(calendarValue('2026-12-10','8','5')).toBe('2026-12-10T08:05')
    expect(calendarValue('2026-02-29','8','5')).toBeNull()
    expect(calendarValue('2026-12-10','24','00')).toBeNull()
    expect(calendarValue('2026-12-10','08','60')).toBeNull()
    expect(calendarValue('2026-12-10','','00')).toBeNull()
  })
})

describe('rental details navigation', () => {
  it('preserves the selected Vietnam wall-clock values through the URL', () => {
    const start = '2026-12-10T08:05', end = '2026-12-10T10:05'
    expect(readRentalSearchParams(rentalSearchParams(start, end))).toEqual({ start, end })
  })
  it('preserves a single selected date and ignores malformed dates', () => {
    expect(readRentalSearchParams(rentalSearchParams('2026-12-10T08:05', ''))).toEqual({ start: '2026-12-10T08:05', end: '' })
    expect(readRentalSearchParams('?start=2026-02-30T12%3A00&end=invalid')).toEqual({ start: '', end: '' })
    expect(rentalSearchParams('', '')).toBe('')
  })
  it('shows the exact minimum rental message for 119 minutes and accepts 120 minutes', () => {
    const now = new Date('2026-12-09T17:30:00Z')
    expect(rentalPeriodError('2026-12-10T08:00', '2026-12-10T09:59', now)).toBe('Thời gian thuê xe tối thiểu là 2 giờ')
    expect(rentalPeriodError('2026-12-10T08:00', '2026-12-10T10:00', now)).toBeNull()
  })
  it('rejects invalid dates before calculating duration', () => {
    expect(rentalPeriodError('2026-02-30T12:00','2026-03-02T12:00')).toBe('Ngày hoặc giờ không hợp lệ.')
  })
})


describe('calendar shared by different business forms', () => {
  const now = new Date('2026-12-09T17:30:25Z')
  it('keeps rental lead time unchanged', () => expect(calendarLowerBound('rental', '', now)).toBe('2026-12-10T00:46'))
  it('allows owner blocking from the next minute, not rental lead time', () => expect(calendarLowerBound('future', '', now)).toBe('2026-12-10T00:31'))
  it('allows historical filter and promotion dates', () => expect(calendarLowerBound('any', '', now)).toBe(''))
  it('preserves an existing historical promotion value', () => expect(calendarInitialValue('2026-11-01T08:15', '', '', now)).toBe('2026-11-01T08:15'))
  it('honors an explicit minimum independent of rental duration', () => expect(calendarLowerBound('any', '2026-11-01T08:16', now)).toBe('2026-11-01T08:16'))
  it('clamps the initial date to the minimum', () => expect(calendarInitialValue('', '2026-12-11T09:00', '', now)).toBe('2026-12-11T09:00'))
  it('clamps the initial date to a historical maximum', () => expect(calendarInitialValue('', '', '2026-11-30T12:00', now)).toBe('2026-11-30T12:00'))
  it('keeps historical years when navigating the calendar', () => {
    expect(monthShift('0099-12', 1)).toBe('0100-01')
    expect(calendarDays('0096-02')).toContain('0096-02-29')
  })
})
