import { describe, expect, it } from 'vitest'
import { apiErrorMessage } from './errorMessages'

const failure = (code: string) => ({ code, field: null, message: 'internal details' })

describe('Friendly API errors', () => {
  it('explains transaction filter validation', () => {
    expect(apiErrorMessage(400, [failure('VALIDATION_ERROR')], '/payments/my-transactions')).toContain('lọc giao dịch')
  })
  it('does not display unknown codes or raw messages', () => {
    const text = apiErrorMessage(500, [failure('NEW_INTERNAL_ERROR')])
    expect(text).not.toContain('NEW_INTERNAL_ERROR')
    expect(text).not.toContain('internal details')
  })
  it('does not encourage resubmitting a committed booking', () => {
    expect(apiErrorMessage(503, [failure('BOOKING_COMMITTED_DETAIL_UNAVAILABLE')])).toContain('không gửi lại')
  })
  it('preserves invalid credential guidance', () => {
    expect(apiErrorMessage(401, [failure('INVALID_CREDENTIALS')])).toContain('mật khẩu')
  })
})
