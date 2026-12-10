import { Link } from 'react-router-dom'
import { UserRound } from 'lucide-react'
import { NotificationBell } from './NotificationBell'
import { useAuth } from './useAuth'

export function AccountNav() {
  const { session } = useAuth()
  if (!session) return <div className="flex items-center gap-2">
    <Link to="/login" className="rounded-lg border border-white/30 bg-white/10 px-3 py-2 text-sm font-medium text-white hover:bg-white/20">Đăng nhập</Link>
    <Link to="/register" className="rounded-lg bg-white px-3 py-2 text-sm font-semibold text-[#075f7d] hover:bg-[#e4f6fb]">Đăng ký</Link>
  </div>
  return <div className="flex shrink-0 items-center gap-3">
    <NotificationBell />
    <Link to="/account" aria-label={`Tài khoản: ${session.account.displayName}`} className="mr-account-chip">
      <span className="mr-account-name">{session.account.displayName}</span>
      <span className="mr-account-avatar"><UserRound size={21} strokeWidth={1.7} aria-hidden="true"/></span>
    </Link>
  </div>
}
