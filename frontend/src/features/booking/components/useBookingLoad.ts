import { useEffect, useState } from 'react'
import { errorText } from './bookingHelpers'
export function useLoad<T>(load: (signal: AbortSignal) => Promise<T>, revision = 0, shouldPoll?: (data: T) => boolean) {
  type Result = { data?: T; error: string; loading: boolean; pollExhausted?: boolean }
  const [state, setState] = useState<{ load: typeof load; revision: number; result: Result } | null>(null)
  useEffect(() => {
    const c = new AbortController()
    let active = true
    let timer: number | undefined
    let remaining = 10
    let latest: T | undefined
    async function fetchData(background = false) {
      if (!active) return
      try {
        const data = await load(c.signal)
        if (!active) return
        latest = data
        const waiting = shouldPoll?.(data) === true
        setState({load,revision,result:{data,error:'',loading:false,pollExhausted:waiting && remaining === 0}})
        if (waiting && remaining > 0) {
          timer = window.setTimeout(() => {
            remaining -= 1
            void fetchData(true)
          }, 3000)
        }
      } catch (e: unknown) {
        if (active && !c.signal.aborted) setState({load,revision,result:{data:background ? latest : undefined,error:errorText(e),loading:false,pollExhausted:background}})
      }
    }
    void Promise.resolve().then(() => fetchData())
    return () => { active = false; c.abort(); window.clearTimeout(timer) }
  }, [load,revision,shouldPoll])
  return state?.load===load && state.revision===revision ? state.result : { error:'', loading:true } as Result
}
