
import { NotificationBell } from './NotificationBell'
import { Link } from 'react-router-dom'
import { useAuth } from './useAuth'

export function AccountNav() {
    const { session } = useAuth()

    if (!session) {
        return (
            <>
                <Link to="/login" className="hover:text-blue-700">
                    Đăng nhập
                </Link>
                <Link
                    to="/register"
                    className="rounded-lg bg-blue-700 px-4 py-2 text-white"
                >
                    Đăng ký
                </Link>
            </>
        )
    }

    const roles = session.account.effectiveRoles

    return (
        <>
            {!roles.includes('ADMIN') && (
                <>
                    <Link to="/my-bookings">Chuyến thuê</Link>

                    {(roles.includes('RENTER') ||
                        roles.includes('VEHICLE_OWNER')) && (
                            <Link to="/payments/my-transactions">Giao dịch</Link>
                        )}
                </>
            )}

            {roles.includes('VEHICLE_OWNER') && (
                <>
                    <Link to="/owner/vehicles">Xe của tôi</Link>
                    <Link to="/owner/bookings">Yêu cầu thuê</Link>
                    <Link to="/owner/promotions">Khuyến mãi</Link>
                    <Link to="/owner/settlements">Quyết toán</Link>
                    <Link to="/owner/statistics">Thống kê</Link>
                </>
            )}

            {roles.includes('ADMIN') && (
                <>
                    <Link to="/admin/accounts">Tài khoản</Link>
                    <Link to="/admin/identity-documents">Duyệt giấy tờ</Link>
                    <Link to="/admin/owner-applications">Duyệt chủ xe</Link>
                    <Link to="/admin/vehicles">Quản lý xe</Link>
                    <Link to="/admin/bookings">Booking</Link>
                    <Link to="/admin/promotions">Khuyến mãi</Link>
                    <Link to="/admin/payments">Thanh toán</Link>
                    <Link to="/admin/statistics">Thống kê</Link>
                </>
            )}

            <div className="ml-2 flex shrink-0 items-center gap-3">
                <NotificationBell />

                <Link
                    to="/account"
                    className="inline-flex items-center gap-2 rounded-lg hover:text-blue-700"
                    aria-label={`Tài khoản: ${session.account.displayName}`}
                >
                    <span className="max-w-44 truncate">
                        {session.account.displayName}
                    </span>

                    <span
                        className="inline-flex h-10 w-10 shrink-0 items-center justify-center rounded-full bg-slate-100 text-slate-500"
                        aria-hidden="true"
                    >
                        <svg
                            width="27"
                            height="27"
                            viewBox="0 0 24 24"
                            fill="currentColor"
                        >
                            <circle cx="12" cy="8" r="4" />
                            <path d="M4 21v-2a8 8 0 0 1 16 0v2z" />
                        </svg>
                    </span>
                </Link>
            </div>
        </>
    )
}
