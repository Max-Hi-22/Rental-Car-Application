import { useState } from 'react'
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { Menu, Home, CarFront, CalendarDays, Wallet, Megaphone, ChartNoAxesCombined, Users, IdCard, ShieldCheck, UserRound, Bell, Monitor, UserRoundX, LogIn, UserPlus, LogOut, Star, TriangleAlert } from 'lucide-react'
import type { LucideIcon } from 'lucide-react'
import { AccountNav } from '../features/account/components/AccountNav'
import { useAction, ErrorNotice } from '../features/account/components/accountUi'
import { signOut } from '../shared/api/sessionStore'
import { useAuth } from '../features/account/components/useAuth'
import logo from '../assets/mrcar-logo-white.svg'
import marineTexture from '../assets/marine-texture.jpg'
import './publicLayout.css'
import '../shared/styles/adminTypography.css'

type MenuItem = { to: string; label: string; icon: LucideIcon }
type MenuGroup = { label: string; items: MenuItem[] }

const publicItems: MenuItem[] = [
  { to: '/', label: 'Trang chủ', icon: Home },
  { to: '/vehicles', label: 'Tìm xe', icon: CarFront },
]
const ownerItems: MenuItem[] = [
  { to: '/owner/vehicles', label: 'Xe của tôi', icon: CarFront },
  { to: '/owner/bookings', label: 'Yêu cầu thuê', icon: CalendarDays },
  { to: '/owner/promotions', label: 'Khuyến mãi', icon: Megaphone },
  { to: '/owner/settlements', label: 'Quyết toán', icon: Wallet },
  { to: '/owner/statistics', label: 'Thống kê', icon: ChartNoAxesCombined },
]
const adminItems: MenuItem[] = [
  { to: '/admin/accounts', label: 'Quản lý tài khoản', icon: Users },
  { to: '/admin/identity-documents', label: 'Duyệt giấy tờ', icon: IdCard },
  { to: '/admin/owner-applications', label: 'Duyệt chủ xe', icon: ShieldCheck },
  { to: '/admin/vehicles', label: 'Quản lý xe', icon: CarFront },
  { to: '/admin/bookings', label: 'Đơn thuê', icon: CalendarDays },
  { to: '/admin/booking-exceptions', label: 'Ngoại lệ thuê xe', icon: TriangleAlert },
  { to: '/admin/reviews', label: 'Đánh giá', icon: Star },
  { to: '/admin/promotions', label: 'Khuyến mãi', icon: Megaphone },
  { to: '/admin/payments', label: 'Thanh toán', icon: Wallet },
  { to: '/admin/statistics', label: 'Thống kê', icon: ChartNoAxesCombined },
]
const authPaths = new Set(['/login', '/register', '/verify-email', '/forgot-password', '/reset-password', '/account/email-change/confirm'])

export function PublicLayout() {
  const { session } = useAuth()
  const navigate = useNavigate()
  const logout = useAction()
  const { pathname, search } = useLocation()
  const [expanded, setExpanded] = useState(() => window.innerWidth >= 900)
  const showSidebar = !authPaths.has(pathname)
  const roles = session?.account.effectiveRoles ?? []
  const groups: MenuGroup[] = [{ label: 'Khám phá', items: publicItems }]

  // Preserve the existing role-based navigation.
  if (session) {
    if (!roles.includes('ADMIN')) {
      const items: MenuItem[] = [{ to: '/my-bookings', label: 'Chuyến thuê', icon: CalendarDays }]
      if (roles.includes('RENTER') || roles.includes('VEHICLE_OWNER')) items.push({ to: '/payments/my-transactions', label: 'Giao dịch', icon: Wallet })
      groups.push({ label: 'Chuyến đi', items })
    }
    if (roles.includes('VEHICLE_OWNER')) groups.push({ label: 'Chủ xe', items: ownerItems })
    if (roles.includes('ADMIN')) groups.push({ label: 'Quản trị', items: adminItems })
    groups.push({ label: 'Tài khoản', items: [
      { to: '/account', label: 'Thông tin cá nhân', icon: UserRound },
      ...(!roles.includes('ADMIN') ? [
        { to: '/account?section=documents', label: 'Hồ sơ CCCD/GPLX', icon: IdCard },
        { to: '/account?section=owner', label: roles.includes('VEHICLE_OWNER') ? 'Hồ sơ chủ xe' : 'Đăng ký chủ xe', icon: CarFront },
      ] : []),
      { to: '/account?section=security', label: 'Bảo mật tài khoản', icon: ShieldCheck },
      { to: '/account?section=sessions', label: 'Phiên đăng nhập', icon: Monitor },
      { to: '/account?section=deactivate', label: 'Vô hiệu hóa tài khoản', icon: UserRoundX },
      { to: '/notifications', label: 'Thông báo', icon: Bell },
    ] })
  } else {
    groups.push({ label: 'Tài khoản', items: [
      { to: '/login', label: 'Đăng nhập', icon: LogIn },
      { to: '/register', label: 'Đăng ký', icon: UserPlus },
    ] })
  }

  function isActive(to: string) {
    const [path, query] = to.split('?')
    if (path === '/account') {
      const section = new URLSearchParams(search).get('section') ?? 'profile'
      return pathname === path && section === (new URLSearchParams(query ?? '').get('section') ?? 'profile')
    }
    return pathname === path || (path !== '/' && pathname.startsWith(`${path}/`))
  }

  return (
    <div className="mr-app-shell">
      <header className="mr-app-header" style={{ backgroundImage: `linear-gradient(100deg, rgba(4,31,53,.86), rgba(5,57,77,.69)), url("${marineTexture}")` }}>
        <div className="mr-header-inner">
          {showSidebar && <button type="button" className="mr-menu-toggle" onClick={() => setExpanded(v => !v)} aria-expanded={expanded} aria-controls="mr-global-sidebar" aria-label={expanded ? 'Thu gọn menu' : 'Mở menu'} title={expanded ? 'Thu gọn menu' : 'Mở menu'}><Menu size={25}/></button>}
          <Link to="/" className="mr-brand" aria-label="MRcar - Trang chủ">
            <img src={logo} alt=""/><span>MR<span>car</span></span>
          </Link>
          <nav className="mr-top-nav" aria-label="Điều hướng chính">
            <NavLink to="/" end className="mr-top-link">Trang chủ</NavLink>
            <NavLink to="/vehicles" className="mr-top-link">Tìm xe</NavLink>
            <AccountNav />
          </nav>
        </div>
      </header>
      <div className={`mr-app-body${showSidebar ? ' has-sidebar' : ''}${expanded ? ' is-expanded' : ''}`}>
        {showSidebar && <>
          {expanded && <button type="button" className="mr-sidebar-backdrop" onClick={() => setExpanded(false)} aria-label="Đóng menu"/>}
          <aside id="mr-global-sidebar" className="mr-global-sidebar" aria-label="Menu chức năng">
            {groups.map(group => <section className="mr-menu-group" key={group.label}>
              <h2 className="mr-menu-heading">{group.label}</h2>
              {group.items.map(({ to, label, icon: Icon }) => <Link key={to} to={to} title={label} aria-label={label} aria-current={isActive(to) ? 'page' : undefined} className={`mr-menu-link${isActive(to) ? ' is-active' : ''}`} onClick={() => { if (window.innerWidth < 900) setExpanded(false) }}><Icon size={21} strokeWidth={1.8} aria-hidden="true"/><span>{label}</span></Link>)}
            </section>)}
            {session && <section className="mr-menu-group">
              <button type="button" className="mr-menu-link mr-menu-logout" disabled={logout.busy} title="Đăng xuất" aria-label="Đăng xuất" onClick={() => void logout.run(async () => { await signOut(false); if (window.innerWidth < 900) setExpanded(false); navigate('/login') })}><LogOut size={21} strokeWidth={1.8} aria-hidden="true"/><span>Đăng xuất</span></button>
              <ErrorNotice text={logout.error}/>
            </section>}
          </aside>
        </>}
        <div className="mr-app-content">
          <div className="mr-app-outlet" data-admin-page={pathname === '/admin' || pathname.startsWith('/admin/') ? 'true' : undefined}><Outlet /></div>
          <footer className="mr-app-footer"><Link to="/" className="font-bold">MR<span className="text-[#075f7d]">car</span></Link><span>© {new Date().getFullYear()} MRcar</span><Link to="/vehicles">Tìm xe</Link></footer>
        </div>
      </div>
    </div>
  )
}
