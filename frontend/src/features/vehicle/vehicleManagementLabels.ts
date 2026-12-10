const labels: Record<string, string> = {
  HATCHBACK: 'Hatchback', SEDAN: 'Sedan', SUV: 'SUV', MPV: 'MPV', PICKUP: 'Bán tải', OTHER: 'Khác',
  MANUAL: 'Số sàn', AUTOMATIC: 'Số tự động', GASOLINE: 'Xăng', DIESEL: 'Dầu diesel', HYBRID: 'Hybrid', ELECTRIC: 'Điện',
  REGISTRATION: 'Giấy đăng ký xe', INSPECTION: 'Giấy đăng kiểm', COMPULSORY_INSURANCE: 'Bảo hiểm bắt buộc',
  DRAFT: 'Bản nháp', PENDING: 'Chờ duyệt', APPROVED: 'Đã duyệt', REJECTED: 'Bị từ chối',
  ACTIVE: 'Đang công khai', HIDDEN: 'Đang ẩn', SUSPENDED: 'Đình chỉ', DELETED: 'Đã xóa',
  EXPIRED: 'Hết hạn', SUPERSEDED: 'Đã thay thế', APPROVE: 'Duyệt', REJECT: 'Từ chối',
}
export const vehicleLabel = (value: string): string => labels[value] ?? value

export function submissionIssueLabel(code: string, imageCount: number): string {
  if (code === 'IMAGE_COUNT') return `Cần từ 3 đến 10 ảnh xe (hiện có ${imageCount} ảnh).`
  if (code === 'PRIMARY_IMAGE') return 'Cần chọn đúng một ảnh chính.'
  const match = /^(REGISTRATION|INSPECTION|COMPULSORY_INSURANCE)_(MISSING|STATUS|EXPIRY)$/.exec(code)
  if (!match) return 'Có điều kiện hồ sơ chưa đạt. Vui lòng tải lại trang và kiểm tra hồ sơ.'
  const name = vehicleLabel(match[1])
  if (match[2] === 'MISSING') return `Chưa tải lên ${name.toLocaleLowerCase('vi')}.`
  if (match[2] === 'STATUS') return `${name}: phiên bản hiện tại không hợp lệ. Vui lòng tải giấy tờ thay thế.`
  return `${name}: đã hết hạn hoặc thiếu ngày hết hạn hợp lệ.`
}
