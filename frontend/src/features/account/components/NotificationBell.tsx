import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { accountApi } from '../api/accountApi'
import { useAuth } from './useAuth'

export function NotificationBell() {
  const { session } = useAuth()
  const accountId = session?.account.accountId
  return accountId ? <UnreadBell key={accountId} /> : null
}

function UnreadBell() {
  const [count, setCount] = useState<number | null>(null)

  useEffect(() => {
    let active = true
    let revision = 0
    async function refresh() {
      const current = ++revision
      try {
        const total = await accountApi.unreadNotificationCount()
        if (active && current === revision) setCount(total)
      } catch {
        if (active && current === revision) setCount(null)
      }
    }
    void refresh()
    const timer = window.setInterval(() => {
      if (document.visibilityState === 'visible') void refresh()
    }, 15000)
    const onRefresh = () => { void refresh() }
    window.addEventListener('focus', onRefresh)
    window.addEventListener('mrcar:notifications-changed', onRefresh)
    document.addEventListener('visibilitychange', onRefresh)
    return () => {
      active = false
      window.clearInterval(timer)
      window.removeEventListener('focus', onRefresh)
      window.removeEventListener('mrcar:notifications-changed', onRefresh)
      document.removeEventListener('visibilitychange', onRefresh)
    }
  }, [])

  const label = count === null ? 'Thông báo' : `Thông báo: ${count} chưa đọc`
  return (
    <Link to="/notifications" aria-label={label} title={label}
      className="relative inline-flex h-11 w-11 shrink-0 items-center justify-center rounded-full text-blue-600 hover:bg-blue-50 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-600">
      <svg aria-hidden="true" width="27" height="27" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round">
        <path d="M18 8a6 6 0 0 0-12 0c0 7-3 7-3 9h18c0-2-3-2-3-9M10 21a2 2 0 0 0 4 0" />
      </svg>
      {count !== null && count > 0 && <span aria-hidden="true" className="absolute -right-1 -top-1 inline-flex h-6 min-w-6 items-center justify-center rounded-full bg-red-600 px-1 text-xs font-bold text-white ring-4 ring-red-100">{count > 99 ? '99+' : count}</span>}
    </Link>
  )
}
