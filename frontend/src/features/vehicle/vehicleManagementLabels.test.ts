import { describe, expect, it } from 'vitest'
import { submissionIssueLabel, vehicleLabel } from './vehicleManagementLabels'

describe('vehicle submission labels', () => {
  it('localizes document types without modifying wire values', () => {
    expect(vehicleLabel('REGISTRATION')).toBe('Giấy đăng ký xe')
    expect(vehicleLabel('INSPECTION')).toBe('Giấy đăng kiểm')
    expect(vehicleLabel('COMPULSORY_INSURANCE')).toBe('Bảo hiểm bắt buộc')
  })
  it('reports current image count and primary image requirement', () => {
    expect(submissionIssueLabel('IMAGE_COUNT', 1)).toContain('hiện có 1 ảnh')
    expect(submissionIssueLabel('PRIMARY_IMAGE', 3)).toContain('một ảnh chính')
  })
  it('distinguishes missing, status and expiry problems', () => {
    expect(submissionIssueLabel('INSPECTION_MISSING', 3)).toContain('Chưa tải lên giấy đăng kiểm')
    expect(submissionIssueLabel('REGISTRATION_STATUS', 3)).toContain('không hợp lệ')
    expect(submissionIssueLabel('COMPULSORY_INSURANCE_EXPIRY', 3)).toContain('hết hạn')
  })
  it('has a safe fallback for unknown issue codes', () => {
    expect(submissionIssueLabel('UNKNOWN', 3)).toContain('tải lại trang')
  })
})
