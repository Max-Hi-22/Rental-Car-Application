import { useCallback, useRef, useState } from 'react'
import { ExceptionTypeValues, type ExceptionType } from '../../../shared/types/enums'
import { formatDateTime } from '../../../shared/utils/format'
import { bookingApi } from '../api/bookingApi'
import type { BookingDetailDto, BookingExceptionDto, BookingView } from '../types/bookingTypes'
import { ErrorNotice } from './bookingUi'
import { button, field, panel, errorText } from './bookingHelpers'
import { useLoad } from './useBookingLoad'
const exceptionLabels: Record<string, string> = {
  RENTER_NO_SHOW: 'Khách thuê không đến nhận xe', OWNER_NO_SHOW: 'Chủ xe không đến giao xe',
  VEHICLE_MISMATCH: 'Xe không đúng thông tin', COLLATERAL_UNAVAILABLE: 'Thiếu tài sản bảo đảm',
  VEHICLE_UNAVAILABLE: 'Xe không khả dụng', ELIGIBILITY_FAILED: 'Không đủ điều kiện thuê hoặc cho thuê',
  TRIP_OVERDUE: 'Trả xe quá hạn', TRIP_EARLY_END: 'Kết thúc chuyến sớm',
  FALSE_TRIP_STATUS: 'Trạng thái chuyến thuê không chính xác', OTHER: 'Sự cố khác',
  VEHICLE_DAMAGE: 'Xe bị hư hỏng', COLLATERAL_NOT_RETURNED: 'Chưa được hoàn trả tài sản bảo đảm',
  OPEN: 'Đang xử lý', RESOLVED: 'Đã giải quyết', DISMISSED: 'Đã bác bỏ',
  DISMISS: 'Bác bỏ báo cáo', CANCEL_OWNER_FAULT: 'Hủy do lỗi chủ xe', CANCEL_RENTER_NO_SHOW: 'Hủy do khách không đến',
  CANCEL_RENTER_FAULT: 'Hủy do lỗi khách thuê', CANCEL_NO_FAULT: 'Hủy không quy lỗi', COMPLETE_TRIP: 'Xác nhận hoàn thành', CONTINUE_TRIP: 'Tiếp tục chuyến',
}
const exceptionLabel = (code: string) => exceptionLabels[code] ?? code
export function ExceptionSummary({item}:{item:BookingExceptionDto}) {return <div className="space-y-2"><p className="font-semibold">{exceptionLabel(item.exceptionType)} · {exceptionLabel(item.exceptionStatus)}</p><p>{formatDateTime(item.openedAt)} {item.isBlocking?'· Đang chặn xử lý chuyến thuê':''}{item.hasActiveSafetyBlock?' · Xe đang bị khóa an toàn':''}</p>{item.reports.map(r=><div key={r.reportId} className="rounded bg-slate-50 p-3"><p className="text-xs">{exceptionLabel(r.exceptionType)} · {formatDateTime(r.createdAt)}</p><p className="whitespace-pre-wrap break-words">{r.reason}</p></div>)}{item.resolution&&<p>Kết quả: {exceptionLabel(item.resolution)} — {item.resolutionReason}</p>}</div>}
export function BookingExceptionPanel({booking,view,reload}:{booking:BookingDetailDto;view:BookingView;reload:()=>void}) {
 const [revision,setRevision]=useState(0),[type,setType]=useState<ExceptionType>('OTHER'),[reason,setReason]=useState(''),[busy,setBusy]=useState(false),[error,setError]=useState('')
 const load=useCallback((signal:AbortSignal)=>bookingApi.exceptions(booking.bookingId,signal),[booking.bookingId]);const state=useLoad(load,revision)
 const canReport=view!=='admin'&&(view==='owner'?booking.ownerId!==null:booking.renterId!==null)&&booking.allowedActions.includes('REPORT_EXCEPTION')
 const [formOpen,setFormOpen]=useState(false),[received,setReceived]=useState(false),[collateralState,setCollateralState]=useState<'returned'|'held'|''>('')
 const pending=useRef(false)
 const canCompleteDamage=view==='owner'&&type==='VEHICLE_DAMAGE'&&booking.allowedActions.includes('CONFIRM_RETURN')
 const canReportCollateral=view==='renter'&&(booking.bookingStatus==='COMPLETED'||(booking.bookingStatus==='IN_PROGRESS'&&Boolean(booking.returnReadyAt)))
 const allowedTypes: readonly ExceptionType[]=ExceptionTypeValues.filter(t=>t!=='COLLATERAL_UNAVAILABLE'&&(view==='owner'?t!=='OWNER_NO_SHOW':t!=='RENTER_NO_SHOW')&&(t!=='COLLATERAL_NOT_RETURNED'||canReportCollateral)&&(t!=='VEHICLE_DAMAGE'||booking.bookingStatus==='IN_PROGRESS'||booking.bookingStatus==='COMPLETED'))
 async function send(){if(pending.current||!allowedTypes.includes(type)||(canCompleteDamage&&received&&!collateralState))return;pending.current=true;setBusy(true);setError('');try{
   if(canCompleteDamage&&received)await bookingApi.confirmReturn(booking.bookingId,true,collateralState==='returned',true,reason)
   else await bookingApi.report(booking.bookingId,type,reason,state.data?.find(x=>x.exceptionStatus==='OPEN')?.exceptionId)
   setReason('');setFormOpen(false);setRevision(n=>n+1);reload()
 }catch(e){setError(errorText(e))}finally{pending.current=false;setBusy(false)}}
 return <section className={panel}>
   <div className="flex flex-wrap items-center justify-between gap-2"><h2 className="text-xl font-bold">Sự cố chuyến thuê</h2>{canReport&&<button type="button" className="rounded-xl border border-red-300 px-4 py-2 text-sm font-semibold text-red-700 hover:bg-red-50" disabled={busy} onClick={()=>setFormOpen(v=>!v)}>{formOpen?'Đóng biểu mẫu':'Báo cáo sự cố'}</button>}</div>
   <ErrorNotice error={state.error||error}/>{state.loading&&<p>Đang tải…</p>}{state.data?.length===0&&<p>Không có báo cáo.</p>}{state.data?.map(item=><ExceptionSummary key={item.exceptionId} item={item}/>)}
   {canReport&&state.data&&formOpen&&<form className="space-y-3 rounded-xl border border-slate-200 p-4" onSubmit={e=>{e.preventDefault();void send()}}>
     <label className="block">Loại sự cố<select className={field} value={type} onChange={e=>{setType(e.target.value as ExceptionType);setReceived(false);setCollateralState('')}}>{allowedTypes.map(t=><option key={t} value={t}>{exceptionLabel(t)}</option>)}</select></label>
     <label className="block">Mô tả (10–1000 ký tự)<textarea className={field} minLength={10} maxLength={1000} required value={reason} onChange={e=>setReason(e.target.value)}/></label>
     {canCompleteDamage&&<div className="space-y-3 rounded-xl bg-amber-50 p-3 text-sm"><label className="flex gap-2"><input type="checkbox" checked={received} onChange={e=>setReceived(e.target.checked)}/> Tôi đã nhận lại xe và kiểm tra tình trạng xe.</label>{received&&<label className="block">Tình trạng tài sản bảo đảm<select required className={field} value={collateralState} onChange={e=>setCollateralState(e.target.value as 'returned'|'held'|'')}><option value="">Chọn tình trạng</option><option value="returned">Đã hoàn trả đầy đủ</option><option value="held">Đang tạm giữ</option></select></label>}{received&&collateralState==='held' &&<p>Chủ xe sẽ khai báo đang tạm giữ tài sản bảo đảm. Đây không phải quyết định tịch thu cọc; quản trị viên cần xử lý sự cố.</p>}</div>}
     <p className="text-sm text-slate-500">Báo cáo không đồng nghĩa với việc hệ thống xác nhận bên nào có lỗi.</p>
     <button className={button} disabled={busy||reason.trim().length<10||!allowedTypes.includes(type)||(canCompleteDamage&&received&&!collateralState)}>{canCompleteDamage&&received?'Gửi báo cáo và hoàn thành chuyến thuê':'Gửi báo cáo'}</button>
   </form>}
 </section>
}
