import { describe, expect, it } from 'vitest'
import { DAY_PRICE, HOUR_PRICE, rangeEndpoints, selectedPriceBounds } from './vehicleSearchFilters'
import { queryString } from './vehicleApi'

describe('vehicle price filters', () => {
  it('keeps finite daily and hourly limits one step inside the unrestricted ends', () => {
    expect(DAY_PRICE).toEqual({ floor: 10000, ceiling: 3000000, step: 10000 })
    expect(HOUR_PRICE).toEqual({ floor: 10000, ceiling: 1000000, step: 10000 })
    expect(rangeEndpoints(DAY_PRICE)).toEqual({lower:0,upper:3010000})
    expect(rangeEndpoints(HOUR_PRICE)).toEqual({lower:0,upper:1010000})
  })
  it('does not restrict untouched ranges', () => expect(selectedPriceBounds('', '', DAY_PRICE)).toEqual({ min: undefined, max: undefined }))
  it('allows each end to be unrestricted independently', () => {
    expect(selectedPriceBounds('', '500000', DAY_PRICE)).toEqual({ min: undefined, max: 500000 })
    expect(selectedPriceBounds('20000', '', HOUR_PRICE)).toEqual({ min: 20000, max: undefined })
  })
  it('retains explicit finite bounds', () => expect(selectedPriceBounds('10000', '3000000', DAY_PRICE)).toEqual({ min: 10000, max: 3000000 }))
  it('rejects inverted and out-of-range values or off-step values', () => {
    expect(() => selectedPriceBounds('300000', '200000', HOUR_PRICE)).toThrow()
    expect(() => selectedPriceBounds('0', '', DAY_PRICE)).toThrow()
    expect(() => selectedPriceBounds('', '1010000', HOUR_PRICE)).toThrow()
    expect(() => selectedPriceBounds('10001', '', DAY_PRICE)).toThrow()
  })
  it('omits unrestricted bounds in the query', () => {
    const {min,max} = selectedPriceBounds('', '3000000', DAY_PRICE)
    const query = new URLSearchParams(queryString({minDailyRate:min,maxDailyRate:max}))
    expect(query.has('minDailyRate')).toBe(false)
    expect(query.get('maxDailyRate')).toBe('3000000')
  })
  it.each(['dailyRateDesc', 'hourlyRateDesc'])('preserves %s in the server query', sortBy => {
    expect(new URLSearchParams(queryString({ sortBy })).get('sortBy')).toBe(sortBy)
  })
})
