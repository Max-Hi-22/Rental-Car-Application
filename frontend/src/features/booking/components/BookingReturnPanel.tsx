import { useRef, useState } from 'react'
import { bookingApi } from '../api/bookingApi'
import type { BookingDetailDto, BookingView } from '../types/bookingTypes'
import { button, secondary, errorText } from './bookingHelpers'
import { ErrorNotice } from './bookingUi'

export function BookingReturnPanel({ booking, view, reload }: { booking: BookingDetailDto; view: BookingView; reload: () => void }) {
  const [open, setOpen] = useState(false)
  const [checkedVehicle, setCheckedVehicle] = useState(false)
  const [checkedCollateral, setCheckedCollateral] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const pending = useRef(false)
  if ((booking.tripFlowVersion ?? 1) < 2) return null
  const canFinish = view === 'owner' && booking.allowedActions.includes('CONFIRM_RETURN')
  async function finish() {
    if (pending.current || !checkedVehicle || !checkedCollateral || !canFinish) return
    pending.current = true; setBusy(true); setError('')
    try { await bookingApi.confirmReturn(booking.bookingId, true, true, false, ''); reload() }
    catch (e) { setError(errorText(e)) }
    finally { pending.current = false; setBusy(false) }
  }
  return <div className="space-y-3">
    {booking.bookingStatus === 'CONFIRMED' && <div className="rounded-xl border border-blue-200 bg-blue-50 p-4 text-sm text-blue-950">
      {booking.pickupReadyAt ? booking.paymentStatus === 'FULLY_PAID' ? 'Đã thanh toán đủ. Hệ thống đang xác nhận bắt đầu chuyến thuê.' : 'Thanh toán phần còn lại khi nhận xe. Chuyến thuê chỉ bắt đầu khi đã thanh toán đủ.' : 'Khoản tiền còn lại sẽ được thanh toán khi đến bước nhận xe.'}
      <button type="button" className={`${secondary} mt-2 block`} onClick={reload}>Cập nhật trạng thái</button>
    </div>}
    {booking.bookingStatus === 'IN_PROGRESS' && <div className="rounded-xl border border-slate-200 bg-slate-50 p-4 text-sm">
      {canFinish || booking.returnReadyAt ? 'Đến bước trả xe. Chủ xe cần xác nhận đã nhận lại xe và tình trạng tài sản bảo đảm.' : 'Chờ đến thời điểm trả xe.'}
      <button type="button" className={`${secondary} mt-2 block`} onClick={reload}>Cập nhật trạng thái</button>
    </div>}
    {booking.bookingStatus === 'COMPLETED' && <p className="rounded-xl border border-slate-200 bg-slate-50 p-4 text-sm">{booking.collateralReturned === true ? 'Chủ xe xác nhận đã hoàn trả tài sản bảo đảm.' : booking.collateralReturned === false ? 'Chủ xe khai báo đang tạm giữ tài sản bảo đảm để xử lý sự cố.' : 'Chưa có xác nhận hoàn trả tài sản bảo đảm.'} Nếu thông tin không đúng thực tế, hãy dùng chức năng Báo cáo sự cố.</p>}
    {canFinish && <button type="button" className={button} onClick={() => setOpen(true)}>Hoàn thành chuyến thuê</button>}
    {canFinish && open && <div role="dialog" aria-modal="true" aria-labelledby="return-title" className="fixed inset-0 z-50 grid place-items-center bg-slate-950/40 p-4" onKeyDown={e => { if (e.key === 'Escape' && !busy) setOpen(false) }}>
      <section className="w-full max-w-lg space-y-4 rounded-2xl bg-white p-6 shadow-xl">
        <h2 id="return-title" className="text-xl font-bold">Xác nhận hoàn thành chuyến thuê</h2>
        <p className="text-sm text-slate-600">Chỉ xác nhận khi đã trực tiếp nhận lại xe. Nếu xe bị hư hỏng hoặc còn vấn đề về tài sản bảo đảm, hãy sử dụng Báo cáo sự cố.</p>
        <label className="flex items-start gap-3 rounded-xl border p-3"><input type="checkbox" checked={checkedVehicle} onChange={e => setCheckedVehicle(e.target.checked)} disabled={busy}/><span>Tôi đã nhận lại xe và kiểm tra tình trạng phương tiện.</span></label>
        <label className="flex items-start gap-3 rounded-xl border p-3"><input type="checkbox" checked={checkedCollateral} onChange={e => setCheckedCollateral(e.target.checked)} disabled={busy}/><span>Tôi đã hoàn trả đầy đủ tài sản bảo đảm cho người thuê.</span></label>
        <ErrorNotice error={error}/>
        <div className="flex flex-wrap justify-end gap-2"><button type="button" className={secondary} disabled={busy} onClick={() => setOpen(false)}>Quay lại</button><button type="button" className={button} disabled={busy || !checkedVehicle || !checkedCollateral} onClick={() => void finish()}>Xác nhận hoàn thành</button></div>
      </section>
    </div>}
  </div>
}
