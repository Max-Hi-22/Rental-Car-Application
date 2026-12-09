import { useEffect, useState } from 'react'
import { errorText } from './bookingHelpers'
export function useLoad<T>(load: (signal: AbortSignal) => Promise<T>, revision = 0) {
  type Result = { data?: T; error: string; loading: boolean }
  const [state, setState] = useState<{ load: typeof load; revision: number; result: Result } | null>(null)
  useEffect(() => {
    const c = new AbortController()
    let active = true
    Promise.resolve().then(() => load(c.signal)).then(data => {
      if (active) setState({load,revision,result:{data,error:'',loading:false}})
    }).catch((e: unknown) => {
      if (active && !c.signal.aborted) setState({load,revision,result:{error:errorText(e),loading:false}})
    })
    return () => { active = false; c.abort() }
  }, [load,revision])
  return state?.load===load && state.revision===revision ? state.result : { error:'', loading:true } as Result
}
