import { Link } from 'react-router-dom'
import { useAuth } from './useAuth'
export function AccountNav() {
  const { session } = useAuth()
  if (!session) return <><Link to="/login" className="hover:text-blue-700">Đăng nhập</Link><Link to="/register" className="rounded-lg bg-blue-700 px-4 py-2 text-white">Đăng ký</Link></>
  const roles = session.account.effectiveRoles
  return <><Link to="/account">{session.account.displayName}</Link><Link to="/notifications">Thông báo</Link>{!roles.includes('ADMIN')&&<Link to="/my-bookings">Chuyến thuê</Link>}{roles.includes('VEHICLE_OWNER')&&<><Link to="/owner/vehicles">Xe của tôi</Link><Link to="/owner/bookings">Yêu cầu thuê</Link><Link to="/owner/promotions">Khuyến mãi</Link></>}{roles.includes('ADMIN')&&<><Link to="/admin/accounts">Tài khoản</Link><Link to="/admin/identity-documents">Duyệt giấy tờ</Link><Link to="/admin/owner-applications">Duyệt chủ xe</Link><Link to="/admin/vehicles">Quản lý xe</Link><Link to="/admin/bookings">Booking</Link><Link to="/admin/promotions">Khuyến mãi</Link></>}</>
}
