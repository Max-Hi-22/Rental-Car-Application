import { useCallback, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { formatMoney, formatDateTime } from '../../../shared/utils/format'
import { VehicleTypeValues, TransmissionTypeValues } from '../../../shared/types/enums'
import { useLoad } from '../../booking/components/useBookingLoad'
import { field, button, panel, secondary, errorText, toVietnamUtc } from '../../booking/components/bookingHelpers'
import { ErrorNotice, Pagination } from '../../booking/components/bookingUi'
import { vehicleApi, queryString } from '../vehicleApi'
import type { VehicleAvailabilityDto } from '../vehicleApi'
import type { PromotionSummaryDto } from '../../../shared/types/contracts'

export function VehicleSearchPage() {
  const [q,setQ]=useState(''),[province,setProvince]=useState(''),[district,setDistrict]=useState(''),[brand,setBrand]=useState(''),[seats,setSeats]=useState('')
  const [type,setType]=useState(''),[transmission,setTransmission]=useState(''),[minPrice,setMinPrice]=useState(''),[maxPrice,setMaxPrice]=useState(''),[minDaily,setMinDaily]=useState(''),[maxDaily,setMaxDaily]=useState(''),[rating,setRating]=useState('')
  const [start,setStart]=useState(''),[end,setEnd]=useState(''),[sort,setSort]=useState('createdAt'),[filter,setFilter]=useState<Record<string,string|number|undefined>>({}),[page,setPage]=useState(1),[error,setError]=useState('')
  const query=queryString({...filter,page,pageSize:12})
  const load=useCallback((signal:AbortSignal)=>vehicleApi.search(query,signal),[query]);const state=useLoad(load)
  return <main className="mx-auto max-w-6xl space-y-6 p-5">
    <header className="rounded-2xl bg-slate-900 p-8 text-white"><p className="text-blue-200">CAR RENTAL / KHÁM PHÁ</p><h1 className="mt-2 text-3xl font-bold">Tìm chiếc xe cho hành trình của bạn</h1><p className="mt-2 text-slate-300">So sánh giá giờ, giá ngày và lịch khả dụng.</p></header>
    <form className={panel} onSubmit={e=>{e.preventDefault();try{if(Boolean(start)!==Boolean(end))throw new Error('Cần nhập cả hai thời điểm.');setFilter({q,provinceCode:province,districtName:district,brand,seats,vehicleType:type,transmissionType:transmission,minHourlyRate:minPrice,maxHourlyRate:maxPrice,minDailyRate:minDaily,maxDailyRate:maxDaily,minRating:rating,scheduledStartAt:start?toVietnamUtc(start):undefined,scheduledEndAt:end?toVietnamUtc(end):undefined,sortBy:sort});setPage(1);setError('')}catch(err){setError(errorText(err))}}}>
      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
        <label>Từ khóa<input className={field} value={q} onChange={e=>setQ(e.target.value)} placeholder="Toyota, Vios…"/></label>
        <label>Mã tỉnh/thành<input className={field} value={province} onChange={e=>setProvince(e.target.value)}/></label>
        <label>Quận/huyện<input className={field} value={district} onChange={e=>setDistrict(e.target.value)}/></label>
        <label>Hãng xe<input className={field} value={brand} onChange={e=>setBrand(e.target.value)}/></label>
        <label>Số ghế<input className={field} type="number" min="2" max="9" value={seats} onChange={e=>setSeats(e.target.value)}/></label>
        <label>Loại xe<select className={field} value={type} onChange={e=>setType(e.target.value)}><option value="">Tất cả</option>{VehicleTypeValues.map(x=><option key={x}>{x}</option>)}</select></label>
        <label>Hộp số<select className={field} value={transmission} onChange={e=>setTransmission(e.target.value)}><option value="">Tất cả</option>{TransmissionTypeValues.map(x=><option key={x}>{x}</option>)}</select></label>
        <label>Điểm đánh giá tối thiểu<input className={field} type="number" min="0" max="5" step="0.1" value={rating} onChange={e=>setRating(e.target.value)}/></label>
        <label>Giá giờ từ<input className={field} type="number" min="0" value={minPrice} onChange={e=>setMinPrice(e.target.value)}/></label>
        <label>Giá giờ đến<input className={field} type="number" min="0" value={maxPrice} onChange={e=>setMaxPrice(e.target.value)}/></label>
        <label>Giá ngày từ<input className={field} type="number" min="0" value={minDaily} onChange={e=>setMinDaily(e.target.value)}/></label>
        <label>Giá ngày đến<input className={field} type="number" min="0" value={maxDaily} onChange={e=>setMaxDaily(e.target.value)}/></label>
        <label>Nhận xe (GMT+7)<input className={field} type="datetime-local" value={start} onChange={e=>setStart(e.target.value)}/></label>
        <label>Trả xe (GMT+7)<input className={field} type="datetime-local" value={end} onChange={e=>setEnd(e.target.value)}/></label>
        <label>Sắp xếp<select className={field} value={sort} onChange={e=>setSort(e.target.value)}><option value="createdAt">Mới nhất</option><option value="hourlyRate">Giá giờ tăng dần</option><option value="dailyRate">Giá ngày tăng dần</option><option value="averageRating">Đánh giá cao nhất</option></select></label>
      </div><ErrorNotice error={error}/><button className={button}>Tìm xe</button>
    </form>
    <ErrorNotice error={state.error}/>{state.loading&&<p role="status">Đang tải xe…</p>}
    {state.data&&<><p className="font-semibold">{state.data.totalItems} xe phù hợp</p><div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">{state.data.items.map(v=><article key={v.vehicleId} className="overflow-hidden rounded-xl border bg-white shadow-sm">
      {v.primaryImageUrl?<img src={v.primaryImageUrl} alt={`${v.brand} ${v.model}`} className="h-48 w-full object-cover"/>:<div className="flex h-48 items-center justify-center bg-slate-100 text-slate-500">Chưa có ảnh</div>}
      <div className="space-y-2 p-4"><h2 className="text-xl font-bold">{v.brand} {v.model}</h2><p className="text-sm text-slate-600">{v.manufactureYear} · {v.seatingCapacity} chỗ · {v.transmissionType}</p><p>{v.districtName}, {v.provinceCode}</p><p>Đánh giá: {v.averageRating??'Chưa có'} ({v.reviewCount})</p><p className="font-semibold text-blue-800">{formatMoney(v.hourlyRate)}/giờ · {formatMoney(v.dailyRate)}/ngày</p>{v.availabilityStatus==='AVAILABLE'&&<p className="text-green-700">Có thể thuê trong khoảng đã chọn</p>}{v.eligiblePromotionCount>0&&<p>{v.eligiblePromotionCount} ưu đãi</p>}<Link className={button} to={`/vehicles/${v.vehicleId}`}>Xem chi tiết</Link></div>
    </article>)}</div><Pagination page={page} total={state.data.totalPages} change={setPage}/></>}
  </main>
}
export function VehiclePublicDetailPage(){
  const {vehicleId=''}=useParams(),[reviewPage,setReviewPage]=useState(1),[start,setStart]=useState(''),[end,setEnd]=useState(''),[busy,setBusy]=useState(false),[error,setError]=useState('')
  const [availability,setAvailability]=useState<VehicleAvailabilityDto|null>(null),[promotions,setPromotions]=useState<PromotionSummaryDto[]>([])
  const load=useCallback((signal:AbortSignal)=>vehicleApi.detail(vehicleId,signal),[vehicleId]);const state=useLoad(load)
  const loadReviews=useCallback((signal:AbortSignal)=>vehicleApi.reviews(vehicleId,reviewPage,signal),[vehicleId,reviewPage]);const reviews=useLoad(loadReviews)
  const v=state.data
  return <main className="mx-auto max-w-5xl space-y-5 p-5"><Link className="text-blue-700 underline" to="/vehicles">← Tìm xe</Link><ErrorNotice error={state.error}/>{state.loading&&<p>Đang tải…</p>}{v&&<>
    <section className={panel}><h1 className="text-3xl font-bold">{v.summary.brand} {v.summary.model}</h1><p>{v.summary.districtName}, {v.summary.provinceCode}</p><div className="grid gap-3 sm:grid-cols-2">{v.images.map(img=><img key={img.imageId} src={img.url} alt="Ảnh phương tiện" className="h-64 w-full rounded-xl object-cover"/>)}</div><p>{v.summary.manufactureYear} · {v.summary.vehicleType} · {v.summary.transmissionType} · {v.fuelType} · {v.summary.seatingCapacity} chỗ</p><p className="whitespace-pre-wrap">{v.description}</p><p className="text-xl font-bold">{formatMoney(v.summary.hourlyRate)}/giờ · {formatMoney(v.summary.dailyRate)}/ngày</p><p>Giá cuối cùng và quy tắc tính phí do Payment xác nhận tại bước báo giá.</p></section>
    <section className={panel}><h2 className="text-xl font-bold">Kiểm tra lịch thuê</h2><form className="space-y-3" onSubmit={async e=>{e.preventDefault();setBusy(true);setError('');setAvailability(null);setPromotions([]);try{const s=toVietnamUtc(start),t=toVietnamUtc(end);setAvailability(await vehicleApi.availability(vehicleId,s,t));setPromotions(await vehicleApi.promotions(vehicleId,s,t))}catch(err){setError(errorText(err))}finally{setBusy(false)}}}><div className="grid gap-3 sm:grid-cols-2"><label>Nhận xe (GMT+7)<input required className={field} type="datetime-local" disabled={busy} value={start} onChange={e=>{setStart(e.target.value);setAvailability(null);setPromotions([])}}/></label><label>Trả xe (GMT+7)<input required className={field} type="datetime-local" disabled={busy} value={end} onChange={e=>{setEnd(e.target.value);setAvailability(null);setPromotions([])}}/></label></div><button className={secondary} disabled={busy}>Kiểm tra lịch</button></form><ErrorNotice error={error}/>{availability&&<div><p className={availability.isAvailable?'text-green-700':'text-red-700'}>{availability.isAvailable?'Có thể thuê':'Không khả dụng'}</p>{availability.intervals.map((i,index)=><p key={index}>{formatDateTime(i.startAt)} – {formatDateTime(i.endAt)}</p>)}</div>}{promotions.map(p=><p key={p.promotionId}>{p.code} · {formatMoney(p.discountAmount)} · Báo giá xác nhận điều kiện</p>)}<Link className={button} to={`/booking/checkout/${vehicleId}`}>Đặt xe</Link></section>
    <section className={panel}><h2 className="text-xl font-bold">Đánh giá của khách thuê</h2><ErrorNotice error={reviews.error}/>{reviews.data&&<>{reviews.data.items.length===0&&<p>Chưa có đánh giá.</p>}{reviews.data.items.map(r=><article key={r.reviewId} className="border-b pb-3"><p className="font-semibold">{r.renterDisplayName} · {r.rating}/5</p><p>{r.comment}</p>{r.reply&&<p className="mt-2 rounded bg-slate-100 p-3">{r.reply.ownerDisplayName}: {r.reply.comment}</p>}</article>)}<Pagination page={reviewPage} total={reviews.data.totalPages} change={setReviewPage}/></>}</section>
  </>}</main>
}
