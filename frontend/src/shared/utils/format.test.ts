import { describe, expect, it } from 'vitest'
import { formatDateTime, formatMoney } from './format'
import { BookingStatusValues, RoleNameValues } from '../types/enums'

describe('shared formatting', () => {
  it('formats VND without fractional digits', () => {
    expect(formatMoney(1400000).replace(/\s/g, '')).toBe('1.400.000₫')
  })

  it('displays UTC timestamps in Vietnam time', () => {
    const text = formatDateTime('2026-12-08T08:00:00Z')
    expect(text).toContain('15:00')
    expect(text).toContain('08/12/2026')
  })
})

describe('shared wire values', () => {
  it('keeps all eight booking states unique', () => {
    expect(BookingStatusValues).toEqual([
      'PENDING', 'ACCEPTED', 'CONFIRMED', 'IN_PROGRESS',
      'COMPLETED', 'REJECTED', 'CANCELLED', 'EXPIRED',
    ])
  })

  it('keeps canonical account roles', () => {
    expect(RoleNameValues).toEqual(['GUEST', 'RENTER', 'VEHICLE_OWNER', 'ADMIN'])
  })
})
