import { useEffect, useRef, useState } from 'react'
import { ConfirmDialog } from './ConfirmDialog'

type Confirmation = { message: string; resolve: (value: boolean) => void }

export function useConfirmDialog() {
  const [pending, setPending] = useState<Confirmation | null>(null)
  const current = useRef<Confirmation | null>(null)
  useEffect(() => () => { current.current?.resolve(false); current.current = null }, [])
  function confirm(message: string): Promise<boolean> {
    if (current.current) return Promise.resolve(false)
    return new Promise(resolve => {
      const request = { message, resolve }
      current.current = request
      setPending(request)
    })
  }
  function finish(value: boolean) {
    const request = current.current
    current.current = null
    setPending(null)
    request?.resolve(value)
  }
  return { confirm, dialog: pending && <ConfirmDialog message={pending.message} finish={finish}/> }
}
