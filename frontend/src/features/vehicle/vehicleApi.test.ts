import { describe, expect, it } from 'vitest'
import { jsonBody, queryString } from './vehicleApi'
describe('vehicle request helpers', () => {
  it('encodes Vietnamese search text', () => expect(new URLSearchParams(queryString({districtName:'Quận 7'})).get('districtName')).toBe('Quận 7'))
  it('omits empty values', () => expect(queryString({q:'',page:1,sortBy:undefined})).toBe('?page=1'))
  it('retains zero-valued search filters', () => expect(queryString({minRating:0})).toBe('?minRating=0'))
  it('does not submit a body with delete', () => expect(jsonBody('DELETE')).toEqual({method:'DELETE'}))
  it('preserves policy versions and payload types', () => expect(jsonBody('PATCH',{version:'AQI=',hourlyRate:100000}).body).toBe('{"version":"AQI=","hourlyRate":100000}'))
})
