import { useEffect, type ReactNode } from 'react'
import { refreshSession } from '../../../shared/api/sessionStore'
import { useAuth } from './useAuth'
export function AuthBootstrap({ children }: { children: ReactNode }) {
  const state = useAuth()
  useEffect(() => { if (!state.ready) void refreshSession() }, [state.ready])
  return state.ready ? <>{children}</> : <main className="p-8" role="status">Đang kiểm tra phiên đăng nhập…</main>
}
