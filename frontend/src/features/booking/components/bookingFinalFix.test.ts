import { describe, expect, it } from 'vitest'
import { ApiClientError } from '../../../shared/api/apiClient'
import { canEditRejectedSubmission } from './bookingHelpers'

function failure(status: number, code: string) {
  return new ApiClientError('error', status, [{ code, field: null, message: 'error' }])
}

describe('Checkout retry policy', () => {
  it.each(['QUOTE_CHANGED', 'QUOTE_EXPIRED', 'PROMOTION_CHANGED', 'QUOTE_CHANGED_OR_EXPIRED', 'PROMOTION_QUOTE_CHANGED', 'VEHICLE_UNAVAILABLE', 'VEHICLE_SCHEDULE_CONFLICT'])('allows a new quote after %s', code => {
    expect(canEditRejectedSubmission(failure(409, code))).toBe(true)
  })
  it.each(['REQUEST_PROCESSING', 'IDEMPOTENCY_CONFLICT', 'REQUEST_IN_PROGRESS', 'IDEMPOTENCY_PAYLOAD_MISMATCH', 'QUOTE_ALREADY_USED'])('preserves key for ambiguous %s', code => {
    expect(canEditRejectedSubmission(failure(409, code))).toBe(false)
  })
  it('preserves key after a committed write with unavailable details', () => {
    expect(canEditRejectedSubmission(failure(503, 'BOOKING_COMMITTED_DETAIL_UNAVAILABLE'))).toBe(false)
  })
  it('preserves key after a network failure', () => {
    expect(canEditRejectedSubmission(new TypeError('Failed to fetch'))).toBe(false)
  })
})
