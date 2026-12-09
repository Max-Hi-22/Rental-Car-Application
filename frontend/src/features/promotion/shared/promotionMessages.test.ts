import { describe, expect, it } from 'vitest'
import { promotionMessage } from './promotionMessages'
import { ApiClientError } from '../../../shared/api/apiClient'
import { canEditRejectedSubmission } from '../../booking/components/bookingHelpers'

describe('Promotion feedback', () => {
  it('distinguishes global quota from personal quota', () => {
    expect(promotionMessage('PROMOTION_QUOTA_EXHAUSTED')).not.toBe(promotionMessage('PROMOTION_ACCOUNT_LIMIT'))
  })
  it('does not imply that an indicative list guarantees a discount', () => {
    expect(promotionMessage('FINAL_QUOTE_REQUIRED')).toContain('báo giá')
  })
  it.each(['PROMOTION_EXPIRED', 'PROMOTION_ACCOUNT_LIMIT', 'PROMOTION_QUOTA_EXHAUSTED', 'PROMOTION_INVALID_DISCOUNT'])('allows a fresh quote after %s', code => {
    expect(canEditRejectedSubmission(new ApiClientError('error', 409, [{ code, field: null, message: 'error' }]))).toBe(true)
  })
  it('does not unlock the checkout after an ambiguous service failure', () => {
    expect(canEditRejectedSubmission(new ApiClientError('error', 503, [{ code: 'PROMOTION_UNAVAILABLE', field: null, message: 'error' }]))).toBe(false)
  })
})
