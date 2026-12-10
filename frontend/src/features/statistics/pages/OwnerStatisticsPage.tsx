import { CarFront, CalendarDays, CalendarCheck, CheckCircle2, XCircle, Clock, Ban, UserX, Percent, ShieldAlert, Wallet, SlidersHorizontal, Download, RotateCcw } from 'lucide-react'
import { useCallback, useState } from 'react'
import type { FormEvent } from 'react'
import { ErrorState } from '../../../shared/components/ErrorState'
import { LoadingState } from '../../../shared/components/LoadingState'
import type { StatisticsMetricsDto, StatisticsSeriesDto } from '../../../shared/types/contracts'
import type { StatisticsGroupBy } from '../../../shared/types/enums'
import { formatMoney, formatDateTime } from '../../../shared/utils/format'
import { SearchChoice, SearchDateOnly } from '../../vehicle/components/VehicleSearchControls'
import { vietnamNow } from '../../vehicle/vehicleSearchCalendar'
import { statisticsApi } from '../api/statisticsApi'
import type { OwnerStatisticsFilter, StatisticsArea } from '../api/statisticsApi'
import { useLoad } from '../../booking/components/useBookingLoad'
import { RevenueStatisticsPanel } from '../components/RevenueStatisticsPanel'
import './statisticsPages.css'

const number = (n: number | null | undefined) => n == null ? 'Chưa có dữ liệu' : n.toLocaleString('vi-VN', { maximumFractionDigits: 2 })
function dateAdd(date: string, days: number) { const d = new Date(`${date}T00:00:00Z`); d.setUTCDate(d.getUTCDate() + days); return d.toISOString().slice(0, 10) }
function monthEnd(date: string) { const d = new Date(`${date.slice(0, 7)}-01T00:00:00Z`); d.setUTCMonth(d.getUTCMonth() + 1); d.setUTCDate(0); return d.toISOString().slice(0, 10) }
function initialFilter(): OwnerStatisticsFilter { const today = vietnamNow().slice(0, 10); return { fromDate: `${today.slice(0, 7)}-01`, toDate: monthEnd(today), groupBy: 'DAY' } }
const cards = [
  ['bookingRequestCount', 'Yêu cầu tạo trong kỳ'], ['confirmedBookingCount', 'Xác nhận trong kỳ'], ['completedBookingCount', 'Hoàn thành trong kỳ'], ['cancelledBookingCount', 'Hủy trong kỳ'], ['rejectedBookingCount', 'Từ chối trong kỳ'], ['expiredBookingCount', 'Hết hạn trong kỳ'], ['noShowCount', 'Không đến (đã xác minh)'],
] as const
const vehicleCards = [
  ['vehicleCount', 'Tổng số xe'],
  ['activeVehicleCount', 'Xe đủ điều kiện hoạt động'],
  ['rentedVehicleCount', 'Xe đang thuê hoặc bị chặn an toàn'],
  ['safetyBlockedVehicleCount', 'Xe bị chặn an toàn'],
] as const
const statuses = [ ['PENDING','Chờ xử lý','#94a3b8'], ['ACCEPTED','Đã chấp nhận','#0ea5e9'], ['CONFIRMED','Đã xác nhận','#075f7d'], ['IN_PROGRESS','Đang thuê','#eab308'], ['COMPLETED','Hoàn thành','#16a34a'], ['REJECTED','Từ chối','#9333ea'], ['CANCELLED','Đã hủy','#dc2626'], ['EXPIRED','Hết hạn','#64748b'] ] as const
const reasons: Record<string, string> = { RENTER_REQUEST: 'Khách chủ động hủy', OWNER_REQUEST: 'Chủ xe hủy', RENTER_NO_SHOW: 'Khách không đến', OWNER_NO_SHOW: 'Chủ xe không đến', VEHICLE_UNAVAILABLE: 'Xe không khả dụng', VEHICLE_MISMATCH: 'Xe không đúng thông tin', ELIGIBILITY_FAILED: 'Không đủ điều kiện', NO_FAULT: 'Không xác định lỗi', ADMIN_CORRECTION: 'Quản trị viên hiệu chỉnh', COLLATERAL_UNAVAILABLE: 'Thiếu tài sản bảo đảm (lịch sử)' }
const box = 'mr-st-card'
const primary = 'mr-st-primary'
const secondary = 'mr-st-secondary'
const metricIcons = [CalendarDays, CalendarCheck, CheckCircle2, XCircle, Ban, Clock, UserX]
const fleetIcons = [CarFront, CheckCircle2, Clock, ShieldAlert]
function MetricCard({ label, value, icon: Icon = Wallet }: { label: string; value: string; icon?: typeof Wallet }) { return <article className="mr-st-card mr-st-metric"><div className="mr-st-metric-top"><p>{label}</p><span className="mr-st-icon"><Icon size={18} aria-hidden="true"/></span></div><p className="mr-st-metric-number">{value}</p></article> }
function StatusChart({ metrics }: { metrics: StatisticsMetricsDto }) {
  const values = statuses.map(([key, label, color]) => ({ key, label, color, count: metrics.bookingStatusCounts?.[key] ?? 0 }))
  const total = values.reduce((sum, v) => sum + v.count, 0)
  const arcs = values.map((v,i) => ({ ...v, start: total ? 100 * values.slice(0,i).reduce((sum,x)=>sum+x.count,0)/total : 0, length: total ? 100*v.count/total : 0 }))
  return <section className={box}><h2 className="text-lg font-semibold">Trạng thái yêu cầu trong kỳ</h2><div className="mr-st-chart-grid"><svg viewBox="0 0 120 120" className="mr-st-donut" role="img" aria-label={`Tổng ${total} yêu cầu`}><circle cx="60" cy="60" r="46" stroke="#e2e8f0" strokeWidth="16" fill="none"/>{arcs.filter(v => v.count > 0).map(v => <circle key={v.key} cx="60" cy="60" r="46" fill="none" stroke={v.color} strokeWidth="16" pathLength="100" strokeDasharray={`${v.length} ${100-v.length}`} strokeDashoffset={-v.start} transform="rotate(-90 60 60)"/>)}<text x="60" y="64" textAnchor="middle" fontSize="18" fontWeight="bold">{total}</text></svg><div className="space-y-2">{values.map(v => <div key={v.key} className="flex items-center gap-2 text-sm"><span className="h-2.5 w-2.5 shrink-0 rounded-full" style={{ background: v.color }}/><span className="flex-1">{v.label}</span><b>{v.count}</b><span className="w-12 text-right text-slate-500">{total ? number(100*v.count/total) : '0'}%</span></div>)}</div></div></section>
}
function CancellationChart({ metrics }: { metrics: StatisticsMetricsDto }) {
  const rows = Object.entries(metrics.bookingCancellationReasonCounts ?? {}).sort((a,b) => b[1]-a[1]); const total = rows.reduce((sum, [,v]) => sum+v,0)
  return <section className={box}><h2 className="text-lg font-semibold">Nguyên nhân hủy</h2><div className="mt-3"/>{!total ? <p className="text-sm text-slate-500">Không có quyết định hủy.</p> : <div className="space-y-3">{rows.map(([key, count]) => <div key={key}><div className="mb-1 flex justify-between gap-2 text-sm"><span>{reasons[key] ?? 'Lý do khác'}</span><b>{count}</b></div><div className="h-2 rounded-full bg-slate-100"><div className="h-2 rounded-full bg-[#075f7d]" style={{ width: `${100*count/total}%` }}/></div></div>)}</div>}</section>
}
const trendKeys = [['bookingRequestCount','Yêu cầu','#075f7d'],['completedBookingCount','Hoàn thành','#16a34a'],['cancelledBookingCount','Hủy','#dc2626']] as const
function periodLabel(start: string, group?: StatisticsGroupBy) { const date = start.slice(0,10); return group === 'YEAR' ? date.slice(0,4) : group === 'MONTH' ? `${date.slice(5,7)}/${date.slice(0,4)}` : date.slice(5).split('-').reverse().join('/') }
function TrendChart({ series, group }: { series: StatisticsSeriesDto[]; group?: StatisticsGroupBy }) {
  const max = Math.max(1, ...series.flatMap(s => trendKeys.map(([k]) => s.metrics[k] ?? 0)))
  const w = Math.max(650, series.length * 44), h = 220, x = (i: number) => 40+(w-60)*(series.length===1?0.5:i/Math.max(1,series.length-1)), y = (v:number) => h-36-(h-55)*v/max
  return <section className={box}><h2 className="text-lg font-semibold">Xu hướng chuyến thuê</h2><div className="my-3 flex flex-wrap gap-4 text-xs">{trendKeys.map(([key,label,color])=><span key={key} className="flex items-center gap-1"><span className="h-2.5 w-2.5 rounded-full" style={{background:color}}/>{label}</span>)}</div><div className="mr-st-chart-scroll"><svg width={w} height={h} viewBox={`0 0 ${w} ${h}`} role="img" aria-label="Biểu đồ xu hướng chuyến thuê; số liệu chi tiết ở bảng bên dưới">{[0,0.5,1].map(t=><g key={t}><line x1="35" x2={w-10} y1={y(max*t)} y2={y(max*t)} stroke="#e2e8f0"/><text x="30" y={y(max*t)+4} fontSize="10" textAnchor="end">{number(max*t)}</text></g>)}{trendKeys.map(([key,label,color])=><g key={key}><polyline fill="none" stroke={color} strokeWidth="2.5" points={series.map((s,i)=>`${x(i)},${y(s.metrics[key]??0)}`).join(' ')}/>{series.map((s,i)=><circle key={s.periodStart} cx={x(i)} cy={y(s.metrics[key]??0)} r="3" fill={color}><title>{periodLabel(s.periodStart,group)} · {label}: {s.metrics[key]??0}</title></circle>)}</g>)}{series.map((s,i)=><text key={s.periodStart} x={x(i)} y={h-12} textAnchor="middle" fontSize="10">{periodLabel(s.periodStart,group)}</text>)}</svg></div><details className="mr-st-details"><summary className="cursor-pointer text-sm font-medium text-[#075f7d]">Xem số liệu từng kỳ</summary><div className="mt-2 max-h-72 overflow-auto"><table className="w-full text-left text-sm"><thead><tr><th>Kỳ</th>{trendKeys.map(([k,l])=><th key={k} className="text-right">{l}</th>)}</tr></thead><tbody>{series.map(s=><tr key={s.periodStart} className="border-t border-slate-100"><td className="py-2">{periodLabel(s.periodStart,group)}</td>{trendKeys.map(([k])=><td key={k} className="text-right">{number(s.metrics[k])}</td>)}</tr>)}</tbody></table></div></details></section>
}
export function OwnerStatisticsPage({ area = 'owner' }: { area?: StatisticsArea }) {
  const [filters,setFilters] = useState(initialFilter)
  const [draft,setDraft] = useState(initialFilter)
  const [filterError,setFilterError] = useState('')
  const [exportError,setExportError] = useState('')
  const [exporting,setExporting] = useState(false)
  const load = useCallback((signal: AbortSignal)=>statisticsApi.report(area,filters,signal),[area,filters])
  const loadOptions = useCallback((signal: AbortSignal)=>statisticsApi.options(area,signal),[area])
  const loadOverview = useCallback((signal: AbortSignal) => statisticsApi.overview(area, filters, signal), [area, filters])
  const state = useLoad(load); const options = useLoad(loadOptions)
  const overview = useLoad(loadOverview)
  const report = state.data; const metrics = report?.metrics
  const vehicles = (options.data?.vehicles ?? []).filter(v => !draft.ownerId || v.ownerId === draft.ownerId).filter((v,i,all)=>all.findIndex(x=>x.vehicleId===v.vehicleId)===i)
  function change(next: Partial<OwnerStatisticsFilter>) { setDraft(old=>({...old,...next})) }
  function apply(e: FormEvent) {
    e.preventDefault(); const days = (Date.parse(draft.toDate)-Date.parse(draft.fromDate))/86400000
    if (!draft.fromDate || !draft.toDate || !Number.isFinite(days) || days<0 || days>=366) { setFilterError('Chọn khoảng ngày hợp lệ, tối đa 366 ngày (tính cả hai đầu).'); return }
    setFilterError(''); setFilters({...draft})
  }
  function presetDates(kind: 'today'|'week'|'month'|'previous') {
    const today=vietnamNow().slice(0,10); const first=`${today.slice(0,7)}-01`; const previous=dateAdd(first,-1)
    const dates=kind==='today'?{fromDate:today,toDate:today}:kind==='week'?{fromDate:dateAdd(today,-6),toDate:today}:kind==='month'?{fromDate:first,toDate:monthEnd(today)}:{fromDate:`${previous.slice(0,7)}-01`,toDate:previous}
    return dates
  }
  function preset(kind: 'today'|'week'|'month'|'previous') {
    const next={...draft,...presetDates(kind)}; setDraft(next); setFilters(next); setFilterError('')
  }
  async function exportReport(format:'csv'|'xlsx') { if(!report||exporting)return; setExporting(true);setExportError('');try {await statisticsApi.export(area,filters,format)} catch(e) {setExportError(e instanceof Error?e.message:'Không thể xuất báo cáo.')} finally {setExporting(false)} }
  return <main className="mr-st-page"><header className="mr-st-heading"><h1>{area==='admin'?'Thống kê hệ thống':'Thống kê cho thuê'}</h1></header>
  <form className={`${box} mr-st-filter`} onSubmit={apply}>
    <div className="mr-st-filter-head">
      <h2 className="mr-st-inline"><SlidersHorizontal size={17} aria-hidden="true"/>Bộ lọc</h2>
      <div className="mr-st-presets" role="group" aria-label="Khoảng thời gian">
        {([['today','Hôm nay'],['week','7 ngày'],['month','Tháng này'],['previous','Tháng trước']] as const).map(([k,l])=>{
          const dates=presetDates(k)
          const selected=draft.fromDate===dates.fromDate && draft.toDate===dates.toDate
          return <button key={k} type="button" aria-pressed={selected} onClick={()=>preset(k)}>{l}</button>
        })}
      </div>
    </div>
    <div className={`mr-st-filter-fields ${area==='admin'?'mr-st-filter-admin':''}`}>
      <SearchDateOnly label="Từ ngày" value={draft.fromDate} onChange={v=>change({fromDate:v})} allowPast/>
      <SearchDateOnly label="Đến ngày" value={draft.toDate} onChange={v=>change({toDate:v})} min={draft.fromDate} allowPast/>
      {area==='admin'&&<SearchChoice variant="field" label="Chủ xe" value={draft.ownerId??''} onChange={v=>change({ownerId:v||undefined,vehicleId:undefined})} searchable choices={[{value:'',label:'Tất cả chủ xe'},...(options.data?.owners??[]).map(o=>({value:o.ownerId,label:o.label}))]}/>}
      <SearchChoice variant="field" label="Phương tiện" value={draft.vehicleId??''} onChange={v=>change({vehicleId:v||undefined})} searchable choices={[{value:'',label:'Tất cả xe'},...vehicles.map(v=>({value:v.vehicleId,label:v.label}))]}/>
      <SearchChoice variant="field" label="Nhóm theo" value={draft.groupBy ?? ''} onChange={v=>change({groupBy:v as StatisticsGroupBy})} choices={[{value:'DAY',label:'Ngày'},{value:'MONTH',label:'Tháng'},{value:'YEAR',label:'Năm'}]}/>
    </div>
    <div className="mr-st-filter-actions">
      <button type="button" className={secondary} onClick={()=>{const next=initialFilter();setDraft(next);setFilters(next);setFilterError('')}}><RotateCcw size={14} aria-hidden="true"/>Đặt lại</button>
      <button className={primary} type="submit">Áp dụng</button>
    </div>
    {filterError&&<ErrorState message={filterError}/>}
  </form>
  {options.error&&<ErrorState message={options.error}/>}{state.error&&<ErrorState message={state.error}/>}{state.loading&&<LoadingState message="Đang tải dữ liệu thống kê…"/>}
  <RevenueStatisticsPanel area={area} filters={filters} vehicleLabels={Object.fromEntries((options.data?.vehicles??[]).map(v=>[v.vehicleId,v.label]))}/>
  {!state.error&&!state.loading&&report&&metrics&&<><div className="mr-st-section-head"><div><h2>Báo cáo {report.filter.fromDate.split('-').reverse().join('/')} – {report.filter.toDate.split('-').reverse().join('/')}</h2><p className="text-xs text-slate-500">Cập nhật {formatDateTime(report.asOfAt)} · Giờ Việt Nam</p></div><div className="flex gap-2"><button className={secondary} disabled={exporting} onClick={()=>void exportReport('csv')}><Download size={14} aria-hidden="true"/>CSV</button><button className={primary} disabled={exporting} onClick={()=>void exportReport('xlsx')}><Download size={14} aria-hidden="true"/>Excel</button></div></div>{exportError&&<ErrorState message={exportError}/>}{report.dataQuality==='INSUFFICIENT_HISTORY'&&<p className="rounded-xl border border-amber-200 bg-amber-50 p-3 text-sm text-amber-900">Số liệu có thể chưa đầy đủ.</p>}
  <div className="mr-st-metrics">{cards.map(([key,label],i)=><MetricCard icon={metricIcons[i]} key={key} label={label} value={number(metrics[key])}/>)}<MetricCard icon={Percent} label="Tỷ lệ hủy yêu cầu trong kỳ" value={metrics.requestCancellationRate==null?'Chưa có dữ liệu':`${number(metrics.requestCancellationRate)}%`}/></div><div className="mr-st-pair"><MetricCard label="Giá trị yêu cầu trước giảm giá" value={metrics.grossBookingValue==null?'—':formatMoney(metrics.grossBookingValue)}/><MetricCard label="Giá trị yêu cầu sau giảm giá" value={metrics.netBookingValue==null?'—':formatMoney(metrics.netBookingValue)}/></div><p className="text-xs text-slate-500">Bao gồm yêu cầu bị hủy hoặc từ chối.</p>
  <div className="mr-st-analysis"><TrendChart series={report.series} group={report.filter.groupBy}/><StatusChart metrics={metrics}/></div><CancellationChart metrics={metrics}/>
  <section className={box}><h2 className="text-lg font-semibold">Hoạt động theo từng xe</h2><div className="mt-3"/>{report.rows.length===0?<p className="text-sm text-slate-500">Chưa có dữ liệu.</p>:<div className="overflow-x-auto"><table className="w-full min-w-[680px] text-left text-sm"><thead className="bg-slate-50"><tr>{['Xe','Yêu cầu','Xác nhận','Hoàn thành','Hủy','Tỷ lệ hủy','Giá trị sau giảm'].map((l,i)=><th key={l} className={`p-3 ${i?'text-right':''}`}>{l}</th>)}</tr></thead><tbody>{report.rows.map(r=><tr key={r.entityId} className="border-t border-slate-100"><td className="p-3 font-medium">{r.label}</td>{(['bookingRequestCount','confirmedBookingCount','completedBookingCount','cancelledBookingCount'] as const).map(k=><td key={k} className="p-3 text-right">{number(r.metrics[k])}</td>)}<td className="p-3 text-right">{r.metrics.requestCancellationRate==null?'—':`${number(r.metrics.requestCancellationRate)}%`}</td><td className="p-3 text-right">{formatMoney(r.metrics.netBookingValue??0)}</td></tr>)}</tbody></table></div>}</section></>}
  <section className="mr-st-section">
    <div className="mr-st-section-head"><h2>Tổng quan phương tiện</h2></div>
    <p className="mr-st-note">Trạng thái hiện tại · Các nhóm có thể trùng nhau</p>
    {overview.error && <ErrorState message={overview.error}/>}
    {overview.loading && <LoadingState message="Đang tải tổng quan phương tiện…"/>}
    {!overview.error && !overview.loading && overview.data && <><p className="text-xs text-slate-500">Cập nhật {formatDateTime(overview.data.asOfAt)} · Giờ Việt Nam</p><div className="mr-st-metrics">{vehicleCards.map(([key,label],i) => <MetricCard icon={fleetIcons[i]} key={key} label={label} value={number(overview.data?.metrics[key] ?? 0)}/>)}</div></>}
  </section>
  </main>
}
