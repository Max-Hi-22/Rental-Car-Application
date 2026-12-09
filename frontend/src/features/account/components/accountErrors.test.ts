import { describe, expect, it } from 'vitest'
import { ApiClientError } from '../../../shared/api/apiClient'
import { accountError } from './accountErrors'

describe('Account error messages', () => {
  it('shows domain code and trace id for mismatching identity', () => {
    const error = new ApiClientError('Không thể thực hiện yêu cầu.', 409, [{ code: 'IDENTITY_MISMATCH', field: null, message: 'Conflict' }], 'test-trace')
    expect(accountError(error)).toContain('không khớp')
    expect(accountError(error)).toContain('IDENTITY_MISMATCH')
    expect(accountError(error)).toContain('test-trace')
  })
  it('does not tell user to register again when mail fails after account creation', () => {
    const error = new ApiClientError('Lỗi gửi mail', 503, [{ code: 'ACCOUNT_CREATED_EMAIL_DELIVERY_FAILED', field: null, message: 'Unavailable' }])
    expect(accountError(error)).toContain('Tài khoản đã được tạo')
  })
})
