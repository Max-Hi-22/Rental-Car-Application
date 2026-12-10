import { useEffect, useId, useRef } from 'react'

export type ConfirmOptions = { title?: string; confirmLabel?: string; details?: readonly string[] }

export function ConfirmDialog({ message, finish, options }: { message: string; finish: (value: boolean) => void; options?: ConfirmOptions }) {
  const titleId = useId(), messageId = useId()
  const ref = useRef<HTMLDialogElement>(null)
  useEffect(() => {
    const node = ref.current
    if (node && !node.open) node.showModal()
    return () => { if (node?.open) node.close() }
  }, [])
  return <dialog ref={ref} aria-labelledby={titleId} aria-describedby={messageId} onCancel={e => { e.preventDefault(); finish(false) }} className="m-auto w-11/12 max-w-md rounded-2xl border border-slate-200 bg-white p-6 text-slate-900 shadow-2xl backdrop:bg-slate-950/50 backdrop:backdrop-blur-sm">
    <div className="mb-4 flex h-12 w-12 items-center justify-center rounded-full bg-blue-50 text-blue-700" aria-hidden="true"><svg width="25" height="25" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2"><circle cx="12" cy="12" r="10"/><path d="M12 8v4m0 4h.01" strokeLinecap="round"/></svg></div>
    <h2 id={titleId} className="text-xl font-bold">{options?.title ?? 'Xác nhận thao tác'}</h2>
    <p id={messageId} className="mt-2 text-sm leading-relaxed text-slate-600">{message}</p>
    {options?.details?.length ? <ul className="mt-4 space-y-2 rounded-xl border border-slate-200 bg-slate-50 p-4 text-sm text-slate-700">{options.details.map((detail, index) => <li key={index}>{detail}</li>)}</ul> : null}
    <div className="mt-6 flex justify-end gap-3"><button type="button" autoFocus className="rounded-lg border border-slate-300 px-4 py-2 font-medium" onClick={() => finish(false)}>Quay lại</button><button type="button" className="rounded-lg bg-blue-700 px-4 py-2 font-semibold text-white" onClick={() => finish(true)}>{options?.confirmLabel ?? 'Xác nhận'}</button></div>
  </dialog>
}
