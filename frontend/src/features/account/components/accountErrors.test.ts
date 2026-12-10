import { describe, expect, it } from 'vitest'
import { ApiClientError } from '../../../shared/api/apiClient'
import { accountError } from './accountErrors'

describe('Account error messages', () => {
  it('shows a friendly message without technical identifiers', () => {
    const error = new ApiClientError('Không thể thực hiện yêu cầu.', 409, [{ code: 'IDENTITY_MISMATCH', field: null, message: 'Conflict' }], 'test-trace')
    expect(accountError(error)).toContain('không khớp')
    expect(accountError(error)).not.toContain('IDENTITY_MISMATCH')
    expect(accountError(error)).not.toContain('test-trace')
    expect(error.errors[0].code).toBe('IDENTITY_MISMATCH')
    expect(error.traceId).toBe('test-trace')
  })
  it('does not tell user to register again when mail fails after account creation', () => {
    const error = new ApiClientError('Lỗi gửi mail', 503, [{ code: 'ACCOUNT_CREATED_EMAIL_DELIVERY_FAILED', field: null, message: 'Unavailable' }])
    expect(accountError(error)).toContain('Tài khoản đã được tạo')
  })
})
