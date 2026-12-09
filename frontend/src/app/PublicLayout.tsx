import { Link, Outlet } from 'react-router-dom'
import { AccountNav } from '../features/account/components/AccountNav'

export function PublicLayout() {
  return (
    <div className="flex min-h-screen flex-col bg-slate-50 text-slate-900">
      <header className="border-b border-slate-200 bg-white">
        <div className="mx-auto flex max-w-7xl flex-wrap items-center justify-between gap-4 px-5 py-4">
          <Link to="/" className="text-xl font-bold tracking-tight text-blue-700">MRcar</Link>
          <nav aria-label="Điều hướng chính" className="ml-auto flex flex-wrap items-center justify-end gap-5 text-sm font-medium">
            <Link to="/vehicles" className="hover:text-blue-700">Tìm xe</Link>
            <AccountNav />
          </nav>
        </div>
      </header>
      <div className="flex-1"><Outlet /></div>
      <footer className="border-t border-slate-200 bg-white px-5 py-6 text-center text-sm text-slate-600">MRcar · Nền tảng thuê xe tự lái</footer>
    </div>
  )
}
