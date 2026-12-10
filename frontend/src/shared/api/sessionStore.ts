import { apiErrorMessage } from './errorMessages'
import type { ApiResponse } from '../types/api'
import type { AccountProfileDto, AuthSessionDto } from '../types/contracts'

type AuthState = { session: AuthSessionDto | null; ready: boolean }
let state: AuthState = { session: null, ready: false }
const listeners = new Set<() => void>()
const channel = typeof window !== 'undefined' && typeof BroadcastChannel !== 'undefined' ? new BroadcastChannel('car-rental-auth') : null
let pending: Promise<AuthSessionDto | null> | null = null
let generation = 0
function publish(session: AuthSessionDto | null, broadcast = true) {
  generation++
  state = { session, ready: true }
  listeners.forEach(listener => listener())
  if (broadcast) channel?.postMessage({ session })
}
if (channel) channel.onmessage = (event: MessageEvent<{ session: AuthSessionDto | null }>) => publish(event.data.session, false)
export const getAuthState = () => state
export function subscribeAuth(listener: () => void) { listeners.add(listener); return () => { listeners.delete(listener) } }
export function updateAccount(account: AccountProfileDto) {
  if (state.session?.account.accountId === account.accountId) publish({ ...state.session, account }, false)
}
export function clearSession(expectedToken?: string) {
  if (!expectedToken || state.session?.accessToken === expectedToken) publish(null)
}
async function raw<T>(endpoint: string, options: RequestInit = {}): Promise<T> {
  const headers = new Headers(options.headers)
  headers.set('Accept', 'application/json')
  if (typeof options.body === 'string') headers.set('Content-Type', 'application/json')
  const response = await fetch(`/api/v1${endpoint}`, { ...options, credentials: 'same-origin', headers })
  let result: ApiResponse<T>
  try { result = await response.json() } catch (cause) { throw new Error(apiErrorMessage(response.status, [], endpoint), { cause }) }
  if (!response.ok || !result.success) throw new Error(apiErrorMessage(response.status, result.errors ?? [], endpoint))
  return result.data as T
}
async function csrf(token?: string) {
  const headers = token ? { Authorization: `Bearer ${token}` } : undefined
  return (await raw<{ requestToken: string }>('/auth/csrf', { headers })).requestToken
}
async function exclusive<T>(action: () => Promise<T>): Promise<T> {
  // Chromium/Edge support Web Locks; never suppress reuse detection on unsupported browsers.
  if (typeof navigator !== 'undefined' && navigator.locks) return navigator.locks.request('car-rental-auth-refresh', action)
  return action()
}
export function refreshSession(): Promise<AuthSessionDto | null> {
  if (pending) return pending
  const observed = generation
  pending = exclusive(async () => {
    // Another tab may have refreshed while this tab was waiting for the lock.
    if (generation !== observed) return state.session
    try {
      const requestToken = await csrf()
      const session = await raw<AuthSessionDto>('/auth/refresh', { method: 'POST', headers: { 'X-CSRF-Token': requestToken } })
      if (generation === observed) publish(session)
      return state.session
    } catch {
      if (generation === observed) publish(null, false)
      return state.session
    }
  }).finally(() => { pending = null })
  return pending
}
export async function accessToken() {
  if (state.session && Date.parse(state.session.expiresAt) <= Date.now() + 30000) await refreshSession()
  return state.session?.accessToken
}
export async function signIn(email: string, password: string) {
  return exclusive(async () => {
    const session = await raw<AuthSessionDto>('/auth/login', { method: 'POST', headers: { 'X-CSRF-Token': await csrf() }, body: JSON.stringify({ email, password }) })
    publish(session)
    return session
  })
}
export async function signOut(allSessions: boolean) {
  await accessToken()
  await exclusive(async () => {
    const token = state.session?.accessToken
    if (!token) { publish(null); return }
    await raw('/auth/logout', { method: 'POST', headers: { Authorization: `Bearer ${token}`, 'X-CSRF-Token': await csrf(token) }, body: JSON.stringify({ allSessions }) })
    publish(null)
  })
}
