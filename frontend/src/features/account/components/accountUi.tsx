/* eslint-disable react-refresh/only-export-components -- shared account forms, styles and hooks */
import { useEffect, useId, useState, type ReactNode, type FormEvent } from 'react'
import { Link, Navigate } from 'react-router-dom'
import { useAuth } from './useAuth'
import { accountError } from './accountErrors'
import { ApiClientError } from '../../../shared/api/apiClient'
import { AccessStatePage } from '../../../shared/components/AccessStatePage'
import { LoadingState } from '../../../shared/components/LoadingState'
export const panel = 'space-y-4 rounded-xl border border-slate-200 bg-white p-5 shadow-sm'
export const field = 'mt-1 block w-full rounded-lg border border-slate-300 px-3 py-2'
export const button = 'rounded-lg bg-blue-700 px-4 py-2 text-white disabled:opacity-50'
export const secondary = 'rounded-lg border border-slate-300 px-4 py-2 disabled:opacity-50'
export function ErrorNotice({ text }: { text: string }) { return text ? <p role="alert" className="rounded bg-red-50 p-3 text-red-800">{text}</p> : null }
export function Guard({ children, admin = false, owner = false, nonAdmin = false }: { children: ReactNode; admin?: boolean; owner?: boolean; nonAdmin?: boolean }) {
  const { session } = useAuth()
  if (!session) return <Navigate to="/login" replace />
  if (nonAdmin && session.account.effectiveRoles.includes('ADMIN')) return <AccessStatePage forbidden/>
  if (admin && !session.account.effectiveRoles.includes('ADMIN')) return <AccessStatePage forbidden/>
  if (owner && !session.account.effectiveRoles.includes('VEHICLE_OWNER')) return <AccessStatePage forbidden/>
  return <>{children}</>
}
export function Screen({ title, children }: { title: string; children: ReactNode }) { return <main className="mx-auto max-w-5xl space-y-5 p-4 sm:p-6"><h1 className="text-2xl font-bold">{title}</h1>{children}</main> }
export function Input({ label, name, type = 'text', initial, required = true, maxLength, autoComplete, manualEntry = false }: { label: string; name: string; type?: string; initial?: string; required?: boolean; maxLength?: number; autoComplete?: string; manualEntry?: boolean }) {
  const id = useId()
  const [visible, setVisible] = useState(false)
  const [editing, setEditing] = useState(false)
  const isPassword = type === 'password'
  return <div className="block text-sm font-medium">
    <label htmlFor={id}>{label}</label>
    <div className="relative">
      <input id={id} className={`${field}${isPassword ? ' pr-20' : ''}`} name={name} type={isPassword && visible ? 'text' : type} defaultValue={initial} required={required} maxLength={maxLength} autoComplete={autoComplete ?? (isPassword ? 'current-password' : undefined)} readOnly={manualEntry && !editing} onFocus={() => setEditing(true)} />
      {isPassword && <button type="button" className="absolute inset-y-0 right-0 px-3 text-sm font-medium text-blue-700 focus-visible:outline-2 focus-visible:outline-blue-700" aria-controls={id} aria-label={`${visible ? 'Ẩn' : 'Hiện'} ${label.toLowerCase()}`} onClick={() => setVisible(value => !value)}>{visible ? 'Ẩn' : 'Hiện'}</button>}
    </div>
  </div>
}
export function getText(data: FormData, name: string) { return String(data.get(name) ?? '') }
export function useAction() {
  const [busy, setBusy] = useState(false); const [error, setError] = useState(''); const [message, setMessage] = useState('')
  async function run(action: () => Promise<unknown>, success = 'Thành công.') {
    setBusy(true);setError('');setMessage('')
    try { await action();setMessage(success) } catch(e) {setError(accountError(e))} finally {setBusy(false)}
  }
  return { busy, error, message, run }
}
export function ActionForm({ children, label, onSubmit, success, autoComplete }: { children: ReactNode; label: string; onSubmit: (data: FormData) => Promise<unknown>; success?: string; autoComplete?: string }) {
  const action = useAction()
  function submit(event: FormEvent<HTMLFormElement>) { event.preventDefault();const data = new FormData(event.currentTarget);void action.run(() => onSubmit(data), success) }
  return <form className="space-y-3" autoComplete={autoComplete} onSubmit={submit}><ErrorNotice text={action.error}/>{action.message&&<p role="status" className="text-green-800">{action.message}</p>}<fieldset className="space-y-3" disabled={action.busy}>{children}<button className={button} disabled={action.busy}>{action.busy?'Đang xử lý…':label}</button></fieldset></form>
}
export function Loaded<T>({ load, children }: { load: () => Promise<T>; children: (data: T, reload: () => void) => ReactNode }) {
  const [state, setState] = useState<{ data?: T; error?: string; unauthorized?: boolean }>({}); const [revision,setRevision]=useState(0)
  useEffect(() => { let active=true;void load().then(data=>{if(active)setState({data})},e=>{if(active)setState({error:accountError(e,'Không thể tải.'),unauthorized:e instanceof ApiClientError&&e.status===401})});return()=>{active=false} },[load,revision])
  const reload=()=>{setState({});setRevision(x=>x+1)}
  if(state.error)return <section className={panel}><ErrorNotice text={state.error}/><button className={secondary} onClick={reload}>Thử lại</button>{state.unauthorized&&<Link className="ml-3 underline" to="/login">Đăng nhập</Link>}</section>
  if(!('data' in state))return <LoadingState/>
  return <>{children(state.data as T,reload)}</>
}
export function Pager({page,total,onChange}:{page:number;total:number;onChange:(page:number)=>void}) {return <div className="flex items-center gap-3"><button className={secondary} disabled={page<=1} onClick={()=>onChange(page-1)}>Trước</button><span>Trang {page} / {Math.max(1,total)}</span><button className={secondary} disabled={page>=total} onClick={()=>onChange(page+1)}>Sau</button></div>}
