import { Link } from 'react-router-dom'
import type { BookingStatus } from '../../../shared/types/enums'
import { secondary, statusText, signInRequiredMessage } from './bookingHelpers'
export function Status({ value }: { value: BookingStatus }) { return <span className="inline-block rounded-full bg-slate-100 px-3 py-1 text-sm font-medium">{statusText[value] ?? value}</span> }
export function ErrorNotice({ error }: { error: string }) { return error ? <div role="alert" className="rounded-lg border border-red-200 bg-red-50 p-3 text-red-800">{error}{error === signInRequiredMessage && <> <Link className="underline" to="/login">Đăng nhập</Link></>}</div> : null }
export function Pagination({ page, total, change }: { page:number; total:number; change:(n:number)=>void }) { return <nav aria-label="Phân trang" className="flex items-center justify-between gap-3"><button className={secondary} disabled={page<=1} onClick={()=>change(page-1)}>Trước</button><span>Trang {page} / {Math.max(total,1)}</span><button className={secondary} disabled={page>=total} onClick={()=>change(page+1)}>Sau</button></nav> }
