import { useSyncExternalStore } from 'react'
import { getAuthState, subscribeAuth } from '../../../shared/api/sessionStore'
export function useAuth() { return useSyncExternalStore(subscribeAuth, getAuthState, getAuthState) }
