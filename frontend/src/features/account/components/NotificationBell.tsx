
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

  // Refresh unread notifications
  useEffect(() => {
    let active = true
    let revision = 0

    async function refresh() {
      const current = ++revision

      try {
        const total = await accountApi.unreadNotificationCount()

        if (active && current === revision) {
          setCount(total)
        }
      } catch {
        if (active && current === revision) {
          setCount(null)
        }
      }
    }

    void refresh()

    const timer = window.setInterval(() => {
      if (document.visibilityState === 'visible') {
        void refresh()
      }
    }, 15000)

    const onRefresh = () => {
      void refresh()
    }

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

  const label =
    count === null
      ? 'Thông báo'
      : `Thông báo: ${count} chưa đọc`

  return (
    <Link
      to="/notifications"
      aria-label={label}
      title={label}
      className="group relative inline-flex h-10 w-10 shrink-0 items-center justify-center rounded-xl border border-white/25 bg-white/10 text-white shadow-sm backdrop-blur-md transition-all duration-200 hover:bg-white/20 hover:!text-white active:scale-95 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[#a2e7f2]"
    >
      {/* Bell icon */}
      <svg
        aria-hidden="true"
        width="22"
        height="22"
        viewBox="0 0 24 24"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.7"
        strokeLinecap="round"
        strokeLinejoin="round"
        className="transition-transform duration-200 group-hover:rotate-12 motion-reduce:transition-none motion-reduce:transform-none"
      >
        <path d="M18 8a6 6 0 0 0-12 0c0 7-3 7-3 9h18c0-2-3-2-3-9M10 21a2 2 0 0 0 4 0" />
      </svg>

      {/* Unread badge */}
      {count !== null && count > 0 && (
        <span
          aria-hidden="true"
          className="absolute -top-1.5 -right-1.5 inline-flex h-5 min-w-5 items-center justify-center rounded-full border-2 border-[#073b50] bg-red-500 px-1 text-[10px] leading-none font-semibold text-white"
        >
          {count > 99 ? '99+' : count}
        </span>
      )}
    </Link>
  )
}
