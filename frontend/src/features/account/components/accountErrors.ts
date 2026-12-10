import { ApiClientError } from '../../../shared/api/apiClient'

const messages: Record<string, string> = {
  EMAIL_RESEND_COOLDOWN: 'Chưa thể gửi lại mã. Đợi ít nhất 60 giây, tối đa 5 yêu cầu trong 15 phút.',
  EMAIL_NOT_VERIFIED: 'Hãy xác minh email trước khi thực hiện thao tác này.',
  EMAIL_DELIVERY_UNAVAILABLE: 'Dịch vụ email chưa sẵn sàng. Thử lại sau hoặc kiểm tra cấu hình SMTP.',
  ACCOUNT_CREATED_EMAIL_DELIVERY_FAILED: 'Tài khoản đã được tạo nhưng chưa gửi được mã. Đăng nhập hoặc dùng Gửi lại mã sau 60 giây; không cần đăng ký lại.',
  TOKEN_INVALID_OR_EXPIRED: 'Mã không đúng, đã hết hạn hoặc đã dùng hết số lần thử. Kiểm tra lại hoặc yêu cầu mã mới.',
  IDENTITY_MISMATCH: 'Họ tên pháp lý hoặc ngày sinh không khớp với giấy tờ đã duyệt.',
  VERSION_CONFLICT: 'Dữ liệu đã thay đổi. Tải lại trang trước khi thực hiện.',
  DOCUMENT_REVIEW_NOT_ALLOWED: 'Hồ sơ không còn đủ điều kiện xét duyệt. Tải lại danh sách.',
  LICENSE_NOT_ELIGIBLE: 'Hạng giấy phép lái xe chưa đáp ứng điều kiện.',
  DOCUMENT_INVALID: 'Thông tin giấy tờ không hợp lệ. Kiểm tra lại ngày sinh, số giấy tờ và ngày hết hạn.',
  RATE_LIMITED: 'Quá nhiều yêu cầu. Vui lòng thử lại sau.',
  INVALID_CREDENTIALS: 'Email hoặc mật khẩu không đúng, hoặc tài khoản không thể đăng nhập.',
  EMAIL_ALREADY_EXISTS: 'Email đã được đăng ký. Đăng nhập hoặc yêu cầu khôi phục mật khẩu.',
}

export function accountError(error: unknown, fallback = 'Yêu cầu thất bại.'): string {
  if (error instanceof ApiClientError) {
    const codes = error.errors.map(item => item.code).filter(Boolean)
    const code = codes.find(item => messages[item])
    return [code ? messages[code] : error.message, codes.join(', '), error.traceId ? `Mã tra cứu: ${error.traceId}` : ''].filter(Boolean).join(' · ')
  }
  return error instanceof Error ? error.message : fallback
}
