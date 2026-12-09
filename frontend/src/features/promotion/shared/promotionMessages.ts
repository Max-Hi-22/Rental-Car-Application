const messages: Readonly<Record<string, string>> = {
  QUOTE_CHANGED: 'Báo giá đã thay đổi. Hãy lấy báo giá mới.',
  QUOTE_EXPIRED: 'Báo giá đã hết hạn. Hãy lấy báo giá mới.',
  QUOTE_CHANGED_OR_EXPIRED: 'Báo giá đã thay đổi hoặc hết hạn. Hãy lấy báo giá mới.',
  REQUEST_PROCESSING: 'Yêu cầu đang được xử lý. Vui lòng thử lại.',
  IDEMPOTENCY_CONFLICT: 'Yêu cầu trùng khóa nhưng khác nội dung. Vui lòng kiểm tra lại.',
  PROMOTION_NOT_FOUND: 'Không tìm thấy mã ưu đãi.',
  PROMOTION_EXPIRED: 'Mã ưu đãi đã hết hạn.',
  PROMOTION_NOT_ELIGIBLE: 'Mã ưu đãi không áp dụng cho tài khoản, xe hoặc điều kiện thuê này.',
  PROMOTION_QUOTA_EXHAUSTED: 'Mã ưu đãi đã hết lượt sử dụng.',
  PROMOTION_ACCOUNT_LIMIT: 'Tài khoản đã đạt giới hạn sử dụng mã ưu đãi.',
  PROMOTION_CHANGED: 'Ưu đãi đã thay đổi. Hãy lấy báo giá mới.',
  PROMOTION_QUOTE_CHANGED: 'Ưu đãi đã thay đổi hoặc hết lượt. Hãy lấy báo giá mới.',
  PROMOTION_INVALID_DISCOUNT: 'Mức giảm không hợp lệ với giá thuê này.',
  PROMOTION_UNAVAILABLE: 'Mã ưu đãi hiện không khả dụng.',
  PROMOTION_QUOTA_EXCEEDED: 'Mã ưu đãi đã hết lượt sử dụng.',
  FINAL_QUOTE_REQUIRED: 'Cần báo giá để xác nhận điều kiện áp dụng.',
}

export function promotionMessage(code: string): string {
  return messages[code] ?? code
}
