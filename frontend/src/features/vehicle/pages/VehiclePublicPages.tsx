import { CarFront, KeyRound, Gauge, Fuel, Car, MapPin, Navigation, Route, Compass, BatteryCharging, Wrench, TrafficCone } from 'lucide-react'
import { getProvinceName } from '../../../shared/utils/provinces'
import { useCallback, useState } from 'react'
import { Link, useLocation, useParams } from 'react-router-dom'
import { formatMoney } from '../../../shared/utils/format'
import { VehicleTypeValues, TransmissionTypeValues } from '../../../shared/types/enums'
import { useLoad } from '../../booking/components/useBookingLoad'
import { field, panel, errorText, toVietnamUtc } from '../../booking/components/bookingHelpers'
import { ErrorNotice, Pagination } from '../../booking/components/bookingUi'
import { vehicleApi, queryString } from '../vehicleApi'
import { BookingRentalPanel } from '../../booking/components/BookingRentalPanel'

import { DAY_PRICE, HOUR_PRICE, rangeEndpoints, selectedPriceBounds } from '../vehicleSearchFilters'
import { rentalPeriodError, shiftMinutes, rentalSearchParams } from '../vehicleSearchCalendar'
import { SearchChoice, SearchDateTime } from '../components/VehicleSearchControls'
import './vehicleSearch.css'

const transmissionLabels: Record<string, string> = { MANUAL: 'Số sàn', AUTOMATIC: 'Số tự động' }
const typeLabels: Record<string, string> = { HATCHBACK: 'Hatchback', SEDAN: 'Sedan', SUV: 'SUV', MPV: 'MPV', PICKUP: 'Bán tải', OTHER: 'Khác' }

const fuelLabels: Record<string, string> = { GASOLINE: 'Xăng', DIESEL: 'Dầu diesel', HYBRID: 'Hybrid', ELECTRIC: 'Điện', OTHER: 'Khác' }

type PriceRangeProps = { title: string; unit: string; floor: number; ceiling: number; step: number; low: string; high: string; onLow: (value: string) => void; onHigh: (value: string) => void }
function PriceRange({ title, unit, floor, ceiling, step, low, high, onLow, onHigh }: PriceRangeProps) {
  const { lower, upper } = rangeEndpoints({ floor, ceiling, step })
  const min = low === '' ? lower : Number(low), max = high === '' ? upper : Number(high)
  const lowPercent = (min - lower) / (upper - lower) * 100
  const highPercent = (max - lower) / (upper - lower) * 100
  const lowLabel = min === lower ? 'Không giới hạn' : formatMoney(min)
  const highLabel = max === upper ? 'Không giới hạn' : formatMoney(max)
  return <fieldset className="vs-range">
    <legend>{title}</legend>
    <div className="vs-range-track" style={{ background: `linear-gradient(to right,#d5dfed ${lowPercent}%,var(--mr-primary, #075f7d) ${lowPercent}%,var(--mr-primary, #075f7d) ${highPercent}%,#d5dfed ${highPercent}%)` }}>
      <input aria-label={`${title} tối thiểu`} aria-valuetext={lowLabel} type="range" min={lower} max={upper} step={step} value={min} style={{zIndex: min === max && max === ceiling ? 3 : 1}} onChange={e => { const n = Math.min(Number(e.target.value), max, ceiling); onLow(n === lower ? '' : String(n)) }} />
      <input aria-label={`${title} tối đa`} aria-valuetext={highLabel} type="range" min={lower} max={upper} step={step} value={max} style={{zIndex: 2}} onChange={e => { const n = Math.max(Number(e.target.value), min, floor); onHigh(n === upper ? '' : String(n)) }} />
    </div>
    <div className="vs-range-values"><span>Từ <strong>{lowLabel}</strong><button type="button" onClick={()=>onLow(low === '' ? String(floor) : '')}>{low === '' ? `Đặt ${formatMoney(floor)}` : 'Bỏ giá sàn'}</button></span><span>Đến <strong>{highLabel}</strong><button type="button" onClick={()=>onHigh(high === '' ? String(ceiling) : '')}>{high === '' ? `Đặt ${formatMoney(ceiling)}` : 'Bỏ giá trần'}</button></span></div>
    <small>{unit} · Hai đầu thanh: không giới hạn. Nấc kế tiếp: {formatMoney(floor)} / {formatMoney(ceiling)}.</small>
  </fieldset>
}

export function VehicleSearchPage() {
  const [q, setQ] = useState(''), [province, setProvince] = useState(''), [district, setDistrict] = useState(''), [brand, setBrand] = useState('')
  const [seats, setSeats] = useState(''), [type, setType] = useState(''), [transmission, setTransmission] = useState('')
  const [minPrice, setMinPrice] = useState(''), [maxPrice, setMaxPrice] = useState(''), [minDaily, setMinDaily] = useState(''), [maxDaily, setMaxDaily] = useState(''), [rating, setRating] = useState('')
  const [start, setStart] = useState(''), [end, setEnd] = useState(''), [sort, setSort] = useState('createdAt')
  const [open, setOpen] = useState<'price' | 'advanced' | null>(null)
  const [filter, setFilter] = useState<Record<string, string | number | undefined>>({})
  const [page, setPage] = useState(1), [error, setError] = useState('')
  const query = queryString({ ...filter, page, pageSize: 12 })
  const load = useCallback((signal: AbortSignal) => vehicleApi.search(query, signal), [query])
  const state = useLoad(load)
  const loadOptions = useCallback((signal: AbortSignal) => vehicleApi.searchOptions(signal), [])
  const options = useLoad(loadOptions)
  function searchVehicles() {
    try {
      const periodError = rentalPeriodError(start, end)
      if (periodError) throw new Error(periodError)
      const daily = selectedPriceBounds(minDaily, maxDaily, DAY_PRICE)
      const hourly = selectedPriceBounds(minPrice, maxPrice, HOUR_PRICE)
      setFilter({ q, provinceCode: province, districtName: district, brand, seats, vehicleType: type, transmissionType: transmission, minHourlyRate: hourly.min, maxHourlyRate: hourly.max, minDailyRate: daily.min, maxDailyRate: daily.max, minRating: rating, scheduledStartAt: start ? toVietnamUtc(start) : undefined, scheduledEndAt: end ? toVietnamUtc(end) : undefined, sortBy: sort })
      setPage(1); setError('')
    } catch (err) { setError(errorText(err)) }
  }
  function reset() {
    setQ(''); setProvince(''); setDistrict(''); setBrand(''); setSeats(''); setType(''); setTransmission(''); setMinPrice(''); setMaxPrice(''); setMinDaily(''); setMaxDaily(''); setRating(''); setStart(''); setEnd(''); setSort('createdAt'); setFilter({}); setPage(1); setError(''); setOpen(null)
  }
  const priceActive = Boolean(minPrice || maxPrice || minDaily || maxDaily)
  return <div className="vs-page">
    <section className="vs-hero">
      <div className="vs-floating-icons" aria-hidden="true">
        {[CarFront, KeyRound, Gauge, Fuel, Car, MapPin, Navigation, Route, Compass, BatteryCharging, Wrench, TrafficCone, Car, Gauge, Fuel, KeyRound, Route, CarFront, Compass, MapPin, Wrench, Navigation, Car, TrafficCone].map((Icon, index) => (
          <span key={index} className={`vs-floating-icon vs-float-${index + 1}`}><Icon strokeWidth={1.5} /></span>
        ))}
      </div>
      <div className="vs-hero-content"><h1>Tìm xe tự lái</h1><div>Chọn địa điểm và thời gian thuê.</div></div>
    </section>
    <div className="vs-shell">
      <form onSubmit={e => {e.preventDefault(); searchVehicles()}}>
        <div className="vs-glass">
          <SearchChoice variant="glass" label="Tỉnh / Thành phố" value={province} onChange={value => { setProvince(value); setDistrict('') }} searchable hint="Chỉ hiển thị tỉnh/thành có xe đủ điều kiện đăng thuê." choices={[{ value: '', label: 'Tất cả tỉnh/thành phố' }, ...(options.data?.provinceCodes ?? []).map(code => ({ value: code, label: getProvinceName(code) }))]} disabled={options.loading || Boolean(options.error)}/>
          <SearchDateTime label="Nhận xe" value={start} onChange={value => { setStart(value); setError('') }}/>
          <SearchDateTime label="Trả xe" min={start ? shiftMinutes(start, 120) : ''} max={start ? shiftMinutes(start, 43200) : ''} minimumHint="Thời gian thuê xe tối thiểu là 2 giờ" value={end} onChange={value => { setEnd(value); setError('') }}/>
          <button className="vs-primary" type="submit"><svg width="19" height="19" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true"><circle cx="10" cy="10" r="6"/><path d="m15 15 6 6"/></svg>Tìm xe</button>
        </div>
        <div className="vs-filters">
          <SearchChoice label="Loại xe" value={type} onChange={setType} choices={[{value:'',label:'Tất cả'}, ...VehicleTypeValues.map(x=>({value:x,label:typeLabels[x] ?? x}))]}/>
          <SearchChoice label="Hãng xe" value={brand} onChange={setBrand} disabled={options.loading || Boolean(options.error)} searchable choices={[{value:'',label:'Tất cả'}, ...(options.data?.brands ?? []).map(x=>({value:x,label:x}))]}/>
          <SearchChoice label="Số ghế" value={seats} onChange={setSeats} choices={[{value:'',label:'Tất cả'}, ...[2,3,4,5,6,7,8,9].map(n=>({value:String(n),label:`${n} chỗ`}))]}/>
          <SearchChoice label="Hộp số" value={transmission} onChange={setTransmission} choices={[{value:'',label:'Tất cả'}, ...TransmissionTypeValues.map(x=>({value:x,label:transmissionLabels[x] ?? x}))]}/>
          <button type="button" className={`vs-chip ${open === 'price' || priceActive ? 'vs-active' : ''}`} aria-expanded={open === 'price'} onClick={() => setOpen(open === 'price' ? null : 'price')}>Khoảng giá: {priceActive ? 'Đã chọn' : 'Tự do'}</button>
          <button type="button" className={`vs-chip ${open === 'advanced' ? 'vs-active' : ''}`} aria-expanded={open === 'advanced'} onClick={() => setOpen(open === 'advanced' ? null : 'advanced')}>Bộ lọc nâng cao</button>
          <button type="button" className="vs-chip vs-reset" onClick={reset} title="Xóa toàn bộ bộ lọc" aria-label="Xóa toàn bộ bộ lọc"><svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d="M3 12a9 9 0 1 1 2.6 6.4M3 12V5m0 7h7"/></svg></button>
          <SearchChoice variant="sort" label="Sắp xếp" value={sort} onChange={value => {setSort(value);setFilter(previous=>({...previous,sortBy:value}));setPage(1)}} choices={[{value:'createdAt',label:'Mới nhất'},{value:'dailyRate',label:'Giá ngày tăng dần'},{value:'dailyRateDesc',label:'Giá ngày giảm dần'},{value:'hourlyRate',label:'Giá giờ tăng dần'},{value:'hourlyRateDesc',label:'Giá giờ giảm dần'},{value:'averageRating',label:'Đánh giá cao nhất'}]}/>
        </div>
        <ErrorNotice error={options.error}/>
        {open === 'price' && <div className="vs-panel"><div className="vs-price-grid"><PriceRange title="Giá thuê ngày (VND)" unit="VND/ngày" {...DAY_PRICE} low={minDaily} high={maxDaily} onLow={setMinDaily} onHigh={setMaxDaily}/><PriceRange title="Giá thuê giờ (VND)" unit="VND/giờ" {...HOUR_PRICE} low={minPrice} high={maxPrice} onLow={setMinPrice} onHigh={setMaxPrice}/></div><div className="vs-actions"><button type="button" onClick={()=>{setMinPrice('');setMaxPrice('');setMinDaily('');setMaxDaily('');setFilter(previous=>({...previous,minHourlyRate:undefined,maxHourlyRate:undefined,minDailyRate:undefined,maxDailyRate:undefined}));setPage(1)}}>Đặt lại giá</button><button type="submit" className="vs-primary">Áp dụng bộ lọc</button></div></div>}
        {open === 'advanced' && <div className="vs-panel"><div className="vs-advanced-grid"><label>Từ khóa<input className={field} value={q} onChange={e=>setQ(e.target.value)} placeholder="Tên xe, dòng xe..."/></label><label>Quận / Huyện (cũ)<input className={field} value={district} onChange={e=>setDistrict(e.target.value)} placeholder="Nhập quận/huyện cũ"/></label><SearchChoice variant="field" label="Đánh giá tối thiểu" value={rating} onChange={setRating} choices={[{value:"",label:"Tất cả đánh giá"}, ...[1,2,3,4,4.5,5].map(n=>({value:String(n),label:`${n} sao trở lên`}))]}/></div><div className="vs-actions"><button type="button" onClick={reset}>Đặt lại</button><button type="submit" className="vs-primary">Áp dụng bộ lọc</button></div></div>}
        <ErrorNotice error={error || (start && end ? rentalPeriodError(start, end) ?? '' : '')}/>
      </form>
      <section className="vs-results"><ErrorNotice error={state.error}/>{state.loading && <p role="status">Đang tải danh sách xe...</p>}{state.data && <><div className="vs-result-title"><h2>Danh sách xe phù hợp</h2><span>{state.data.totalItems} xe phù hợp</span></div>{state.data.items.length === 0 && <div className="vs-panel">Không tìm thấy xe phù hợp. <button type="button" onClick={reset}>Đặt lại bộ lọc</button></div>}<div className="vs-cards">{state.data.items.map(v=><article className="vs-car" key={v.vehicleId}>{v.primaryImageUrl ? <img src={v.primaryImageUrl} alt={`${v.brand} ${v.model}`} loading="lazy"/> : <div className="vs-no-image">Chưa có ảnh</div>}<div className="vs-car-body"><h3>{v.brand} {v.model} {v.manufactureYear}</h3><p><span className="text-amber-500">★</span> {v.averageRating ?? 'Chưa đánh giá'} ({v.reviewCount})</p><p>{transmissionLabels[v.transmissionType] ?? v.transmissionType} · {v.seatingCapacity} chỗ</p><p>{v.districtName}, {getProvinceName(v.provinceCode)}</p>{v.availabilityStatus==='AVAILABLE' && <p className="text-green-700">Có thể thuê trong khoảng đã chọn</p>}{v.eligiblePromotionCount>0 && <p className="text-orange-600">{v.eligiblePromotionCount} ưu đãi khả dụng</p>}<div className="vs-car-price"><div><strong>{formatMoney(v.dailyRate)}</strong><small>/ngày</small><p>{formatMoney(v.hourlyRate)}/giờ</p></div><Link to={`/vehicles/${v.vehicleId}${rentalSearchParams(start, end)}`}>Xem chi tiết</Link></div></div></article>)}</div>{state.data.totalPages>1 && <Pagination page={page} total={state.data.totalPages} change={setPage}/>}</>}</section>
    </div>
  </div>
}

function RatingStars({ rating }: { rating: number }) {
  return <span className="inline-flex items-center gap-1" aria-label={`${rating} trên 5 sao`}>
    {Array.from({ length: 5 }, (_, i) => <svg key={i} aria-hidden="true" width="20" height="20" viewBox="0 0 24 24" className={i < rating ? 'text-amber-500' : 'text-slate-300'} fill="currentColor"><path d="m12 2 3.1 6.3 6.9 1-5 4.9 1.2 6.9-6.2-3.3-6.2 3.3L7 14.2l-5-4.9 6.9-1L12 2Z"/></svg>)}
  </span>
}

export function VehiclePublicDetailPage() {
  const { vehicleId = '' } = useParams()
  const { search } = useLocation()
  return <VehicleDetailContent key={vehicleId} vehicleId={vehicleId} initialSearch={search}/>
}

function VehicleDetailContent({ vehicleId, initialSearch }: { vehicleId: string; initialSearch: string }) {
  const [reviewPage, setReviewPage] = useState(1)
  const load = useCallback((signal: AbortSignal) => vehicleApi.detail(vehicleId, signal), [vehicleId])
  const state = useLoad(load)
  const loadReviews = useCallback((signal: AbortSignal) => vehicleApi.reviews(vehicleId, reviewPage, signal), [vehicleId, reviewPage])
  const reviews = useLoad(loadReviews)
  const v = state.data
  const fixtureMatch = /^d0000000-0000-4000-8000-000000000(10[0-9]|11[0-9])$/i.exec(vehicleId)
  const photoCreditNumber = fixtureMatch ? Number(fixtureMatch[1]) - 99 : null
  return <main className="mr-vd-page">
    <Link className="mr-vd-back" to="/vehicles">← Tìm xe</Link>
    <ErrorNotice error={state.error}/>{state.loading && <p role="status">Đang tải…</p>}
    {v && <div className="mr-vd-grid">
      <div className="mr-vd-content">
        <section className={`${panel} mr-vd-card`}>
          <h1 className="mr-vd-title">{v.summary.brand} {v.summary.model}</h1>
          <p className="mr-vd-location"><MapPin size={17} aria-hidden="true"/> {v.summary.districtName}, {getProvinceName(v.summary.provinceCode)}</p>
          <div className="mr-vd-gallery">
            {v.images.map((img, index) => <img key={img.imageId} src={img.url} alt={`Ảnh phương tiện ${index + 1}`} loading={index === 0 ? 'eager' : 'lazy'}/>)}
            {v.images.length === 0 && <div className="mr-vd-no-image"><CarFront size={42} aria-hidden="true"/>Chưa có ảnh</div>}
          </div>
          {photoCreditNumber !== null && <a className="text-xs text-slate-600 underline" href={`/catalogue-photo-credits.html#car-${photoCreditNumber}`} target="_blank" rel="noreferrer">Nguồn ảnh tham khảo</a>}
          <h2 className="mr-vd-subtitle">Thông số xe</h2>
          <dl className="mr-vd-specs">
            <div><dt>Năm sản xuất</dt><dd>{v.summary.manufactureYear}</dd></div>
            <div><dt><CarFront size={16} aria-hidden="true"/> Loại xe</dt><dd>{typeLabels[v.summary.vehicleType] ?? v.summary.vehicleType}</dd></div>
            <div><dt><Gauge size={16} aria-hidden="true"/> Hộp số</dt><dd>{transmissionLabels[v.summary.transmissionType] ?? v.summary.transmissionType}</dd></div>
            <div><dt><Fuel size={16} aria-hidden="true"/> Nhiên liệu</dt><dd>{fuelLabels[v.fuelType] ?? v.fuelType}</dd></div>
            <div><dt>Số ghế</dt><dd>{v.summary.seatingCapacity} chỗ</dd></div>
          </dl>
          {v.description && <p className="whitespace-pre-wrap text-sm leading-relaxed">{v.description}</p>}
          <div className="mr-vd-rates">
            <div><span>Giá thuê ngày</span><strong>{formatMoney(v.summary.dailyRate)}<small> / ngày</small></strong></div>
            <div><span>Giá thuê giờ</span><strong>{formatMoney(v.summary.hourlyRate)}<small> / giờ</small></strong></div>
          </div>
        </section>
        <section className={`${panel} mr-vd-card`}><h2 className="text-xl font-bold">Chủ xe</h2><div className="flex items-center gap-3"><span aria-hidden="true" className="grid h-12 w-12 shrink-0 place-items-center rounded-full bg-[#d6f3f8] font-bold text-[#075f7d]">{(v.ownerDisplayName || '?').trim().charAt(0).toLocaleUpperCase('vi')}</span><p className="font-semibold">{v.ownerDisplayName || 'Chưa có thông tin'}</p></div></section>
      </div>
      <div className="mr-vd-booking"><BookingRentalPanel vehicleId={vehicleId} initialSearch={initialSearch}/></div>
      <section className={`${panel} mr-vd-card mr-vd-reviews`}><h2 className="text-xl font-bold">Đánh giá của khách thuê</h2><ErrorNotice error={reviews.error}/>{reviews.data && <>
        {reviews.data.items.length === 0 && <p>Chưa có đánh giá.</p>}
        {reviews.data.items.map(r => <article key={r.reviewId} className="space-y-2 border-b border-slate-200 pb-3"><p className="font-semibold">{r.renterDisplayName}</p><div className="flex items-center gap-2"><RatingStars rating={r.rating}/><span className="text-sm text-slate-600">{r.rating}/5</span></div><p>{r.comment === 'DEMO: xe sạch, trải nghiệm thuê tốt.' ? r.comment.slice(6) : r.comment}</p>{r.comment === 'DEMO: xe sạch, trải nghiệm thuê tốt.' && <p className="text-xs text-slate-500">Đánh giá mẫu</p>}{r.reply && <p className="mt-2 rounded bg-slate-100 p-3">{r.reply.ownerDisplayName}: {r.reply.comment}</p>}</article>)}
        {reviews.data.totalPages > 1 && <Pagination page={reviewPage} total={reviews.data.totalPages} change={setReviewPage}/>}
      </>}</section>
    </div>}
  </main>
}
