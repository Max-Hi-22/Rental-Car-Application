import { Wallet, BadgePercent, CalendarX, Clock, Undo2, Download } from 'lucide-react'
import { useCallback } from 'react'
import { readData, queryString } from '../../booking/api/bookingApi'
import { useLoad } from '../../booking/components/useBookingLoad'
import { formatMoney } from '../../../shared/utils/format'
import { ErrorState } from '../../../shared/components/ErrorState'
import { LoadingState } from '../../../shared/components/LoadingState'
import type { OwnerStatisticsFilter, StatisticsArea } from '../api/statisticsApi'

type Totals = { ownerEarnings: number; customerRental: number; adminSubsidy: number; cancellationFees: number }
type RevenueReport = { asOfAt: string; totals: Totals; refunds: number; awaitingSettlement: number; series: { period: string; totals: Totals }[]; vehicles: { vehicleId: string; totals: Totals }[] }
function RevenueChart({ series, admin }: { series: RevenueReport['series']; admin: boolean }) {
  const values = series.map(s => admin ? s.totals.customerRental : s.totals.ownerEarnings)
  const low = Math.min(0, ...values), high = Math.max(0, ...values), span = high - low || 1
  const width = Math.max(420, series.length * 48 + 84), height = 210
  const y = (v: number) => 16 + (high - v) / span * 150
  const baseline = y(0), step = (width - 84) / Math.max(1, series.length)
  return <section className="mr-st-card"><h3 className="font-semibold">{admin ? 'Giá trị thuê theo thời gian' : 'Doanh thu theo thời gian'}</h3>{!series.length ? <p className="mt-4 text-sm text-slate-500">Chưa có dữ liệu trong kỳ.</p> : <div className="mr-st-chart-scroll"><svg width={width} height={height} viewBox={`0 0 ${width} ${height}`} role="img" aria-label="Biểu đồ giá trị quyết toán theo thời gian">{[low, high, 0].filter((v,i,a)=>a.indexOf(v)===i).map(v=><g key={v}><line x1="76" x2={width-8} y1={y(v)} y2={y(v)} stroke="#d9e3e9"/><text x="70" y={y(v)+4} textAnchor="end" fontSize="10">{v.toLocaleString('vi-VN', {notation:'compact'})}</text></g>)}{series.map((s,i)=>{const v=values[i], x=84+i*step; return <g key={s.period}><rect x={x} y={Math.min(y(v),baseline)} width={Math.min(30,step-12)} height={Math.abs(y(v)-baseline)} rx="3" fill={v<0?'#b45309':'#075f7d'}><title>{s.period}: {formatMoney(v)}</title></rect><text x={x+Math.min(30,step-12)/2} y="192" textAnchor="middle" fontSize="10">{s.period.length>=10?s.period.slice(5,10).split('-').reverse().join('/'):s.period}</text></g>})}</svg></div>}</section>
}
export function RevenueStatisticsPanel({ area, filters, vehicleLabels }: { area: StatisticsArea; filters: OwnerStatisticsFilter; vehicleLabels: Readonly<Record<string, string>> }) {
  const load = useCallback((signal: AbortSignal) => readData<RevenueReport>(`/${area}/statistics/revenue${queryString({ fromDate: filters.fromDate, toDate: filters.toDate, groupBy: filters.groupBy, ownerId: area === 'admin' ? filters.ownerId : undefined, vehicleId: filters.vehicleId })}`, { signal }), [area, filters])
  const state = useLoad(load)
  const report = state.data
  const admin = area === 'admin'
  if (state.error) return <ErrorState message={state.error}/>
  if (state.loading || !report) return <LoadingState message="Đang tải số liệu quyết toán…"/>
  const money = (totals: Totals) => admin ? totals.customerRental : totals.ownerEarnings
  const csv = () => {
    const cell = (v: string | number) => `"${String(v).replace(/"/g, '""')}"`
    const rows: (string | number)[][] = [['MRcar - Quyết toán mô phỏng'], ['Từ ngày',filters.fromDate,'Đến ngày',filters.toDate], ['Kỳ', 'Tiền thuê', 'Trợ giá', 'Phí hủy', 'Thực nhận chủ xe'], ['Toàn kỳ',report.totals.customerRental,report.totals.adminSubsidy,report.totals.cancellationFees,report.totals.ownerEarnings], ...report.series.map(s => [s.period,s.totals.customerRental,s.totals.adminSubsidy,s.totals.cancellationFees,s.totals.ownerEarnings])]
    // Only ISO dates, fixed labels and numeric ledger values are written; no untrusted formula cells.
    const url = URL.createObjectURL(new Blob(['\uFEFF', rows.map(r => r.map(cell).join(',')).join('\r\n')], {type:'text/csv;charset=utf-8'}))
    const a = document.createElement('a'); a.href=url; a.download=`MRcar-quyet-toan-${filters.fromDate}-${filters.toDate}.csv`; a.click(); setTimeout(()=>URL.revokeObjectURL(url),1000)
  }
  const cards = [ ['Tiền thuê đã quyết toán', report.totals.customerRental], ['Trợ giá Admin',report.totals.adminSubsidy], ['Phí hủy được ghi nhận',report.totals.cancellationFees], ['Tiền thuê chờ quyết toán',report.awaitingSettlement], ['Tiền đã hoàn cho khách',report.refunds] ] as const
  const icons = [Wallet, BadgePercent, CalendarX, Clock, Undo2]
  return <section className="mr-st-section mr-st-revenue-section" aria-label="Thống kê quyết toán">
    <div className="mr-st-revenue">
      <div className="flex flex-wrap items-center justify-between gap-3"><h2 className="text-sm font-semibold text-[#526b7a]">{admin?'Tổng giá trị thuê đã quyết toán':'Doanh thu thực nhận của chủ xe'}</h2><button type="button" className="mr-st-secondary" onClick={csv}><Download size={15} aria-hidden="true"/>CSV quyết toán</button></div>
      <p className="mr-st-revenue-value">{formatMoney(money(report.totals))}</p>
      <p className="mt-2 text-xs text-[#526b7a]">Mô phỏng · Không gồm tài sản bảo đảm</p>
    </div>
    <div className="mr-st-metrics mr-st-money-grid">{cards.map(([label,value],i)=>{const Icon=icons[i];return <article key={label} className="mr-st-card mr-st-metric"><div className="mr-st-metric-top"><p>{label}</p><span className="mr-st-icon"><Icon size={18} aria-hidden="true"/></span></div><p className="mr-st-metric-number">{formatMoney(value)}</p></article>})}</div>
    <RevenueChart series={report.series} admin={admin}/>
    <div className="mr-st-pair mr-st-ledger"><article className="mr-st-card"><h3 className="font-semibold">Quyết toán theo thời gian</h3><div className="mt-3 max-h-64 overflow-auto"><table className="w-full text-sm"><thead><tr><th className="text-left">Kỳ</th><th className="text-right">{admin?'Tiền thuê':'Thực nhận'}</th></tr></thead><tbody>{report.series.map(s=><tr className="border-t border-slate-100" key={s.period}><td className="py-2">{s.period}</td><td className="text-right tabular-nums">{formatMoney(money(s.totals))}</td></tr>)}</tbody></table>{!report.series.length&&<p className="mt-3 text-sm text-slate-500">Chưa có bút toán trong kỳ.</p>}</div></article>
    <article className="mr-st-card"><h3 className="font-semibold">Quyết toán theo xe</h3><div className="mt-3 max-h-64 overflow-auto"><table className="w-full text-sm"><thead><tr><th className="text-left">Xe</th><th className="text-right">{admin?'Tiền thuê':'Thực nhận'}</th></tr></thead><tbody>{report.vehicles.map(v=><tr className="border-t border-slate-100" key={v.vehicleId}><td className="py-2">{vehicleLabels[v.vehicleId]??'Xe chưa có tên hiển thị'}</td><td className="text-right tabular-nums">{formatMoney(money(v.totals))}</td></tr>)}</tbody></table>{!report.vehicles.length&&<p className="mt-3 text-sm text-slate-500">Chưa có xe được quyết toán trong kỳ.</p>}</div></article></div>
  </section>
}
