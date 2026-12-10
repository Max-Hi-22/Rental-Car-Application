import { useCallback } from 'react'
import { readData, queryString } from '../../booking/api/bookingApi'
import { useLoad } from '../../booking/components/useBookingLoad'
import { formatMoney, formatDateTime } from '../../../shared/utils/format'
import { ErrorState } from '../../../shared/components/ErrorState'
import { LoadingState } from '../../../shared/components/LoadingState'
import type { OwnerStatisticsFilter, StatisticsArea } from '../api/statisticsApi'

type Totals = { ownerEarnings: number; customerRental: number; adminSubsidy: number; cancellationFees: number }
type RevenueReport = { asOfAt: string; totals: Totals; refunds: number; awaitingSettlement: number; series: { period: string; totals: Totals }[]; vehicles: { vehicleId: string; totals: Totals }[] }
export function RevenueStatisticsPanel({ area, filters, vehicleLabels }: { area: StatisticsArea; filters: OwnerStatisticsFilter; vehicleLabels: Readonly<Record<string, string>> }) {
  const load = useCallback((signal: AbortSignal) => readData<RevenueReport>(`/${area}/statistics/revenue${queryString({ fromDate: filters.fromDate, toDate: filters.toDate, groupBy: filters.groupBy, ownerId: area === 'admin' ? filters.ownerId : undefined, vehicleId: filters.vehicleId })}`, { signal }), [area, filters])
  const state = useLoad(load)
  const report = state.data
  const admin = area === 'admin'
  if (state.error) return <ErrorState message={state.error}/>
  if (!report) return <LoadingState message="Đang tải số liệu quyết toán…"/>
  const money = (totals: Totals) => admin ? totals.customerRental : totals.ownerEarnings
  const csv = () => {
    const cell = (v: string | number) => `"${String(v).replace(/"/g, '""')}"`
    const rows: (string | number)[][] = [['MRcar - Quyết toán mô phỏng'], ['Từ ngày',filters.fromDate,'Đến ngày',filters.toDate], ['Kỳ', 'Tiền thuê', 'Trợ giá', 'Phí hủy', 'Thực nhận chủ xe'], ['Toàn kỳ',report.totals.customerRental,report.totals.adminSubsidy,report.totals.cancellationFees,report.totals.ownerEarnings], ...report.series.map(s => [s.period,s.totals.customerRental,s.totals.adminSubsidy,s.totals.cancellationFees,s.totals.ownerEarnings])]
    // Only ISO dates, fixed labels and numeric ledger values are written; no untrusted formula cells.
    const url = URL.createObjectURL(new Blob(['\uFEFF', rows.map(r => r.map(cell).join(',')).join('\r\n')], {type:'text/csv;charset=utf-8'}))
    const a = document.createElement('a'); a.href=url; a.download=`MRcar-quyet-toan-${filters.fromDate}-${filters.toDate}.csv`; a.click(); setTimeout(()=>URL.revokeObjectURL(url),1000)
  }
  const cards = [ ['Tiền thuê đã quyết toán', report.totals.customerRental], ['Trợ giá Admin',report.totals.adminSubsidy], ['Phí hủy được ghi nhận',report.totals.cancellationFees], ['Tiền thuê chờ quyết toán',report.awaitingSettlement], ['Tiền đã hoàn cho khách',report.refunds] ] as const
  return <section className="space-y-4" aria-label="Thống kê quyết toán">
    <div className="rounded-3xl bg-gradient-to-br from-slate-950 via-blue-950 to-blue-800 p-6 text-white shadow-lg sm:p-8">
      <div className="flex flex-wrap items-center justify-between gap-3"><h2 className="text-sm font-semibold uppercase tracking-wider text-blue-200">{admin?'Tổng giá trị thuê đã quyết toán':'Doanh thu thực nhận của chủ xe'}</h2><button type="button" className="rounded-xl border border-blue-200/50 px-3 py-2 text-sm hover:bg-white/10" onClick={csv}>Xuất CSV quyết toán</button></div>
      <p className="mt-4 break-words text-4xl font-bold tabular-nums sm:text-5xl">{formatMoney(money(report.totals))}</p>
      <p className="mt-2 text-sm text-blue-100">{admin?'Tiền thuê của toàn hệ thống theo bộ lọc, không phải doanh thu của Admin.':'Tổng bút toán thực nhận, gồm tiền thuê, trợ giá, phí hủy và điều chỉnh.'}</p>
      <p className="mt-2 text-xs text-blue-200">Quyết toán mô phỏng · Cập nhật {formatDateTime(report.asOfAt)} · Không tính tài sản bảo đảm</p>
    </div>
    <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">{cards.map(([label,value])=><article key={label} className="rounded-2xl border border-slate-200 bg-white p-4 shadow-sm"><p className="text-sm text-slate-500">{label}</p><p className="mt-2 text-xl font-bold tabular-nums">{formatMoney(value)}</p></article>)}</div>
    <div className="grid gap-4 lg:grid-cols-2"><article className="rounded-2xl border border-slate-200 bg-white p-5"><h3 className="font-semibold">Quyết toán theo thời gian</h3><p className="text-xs text-slate-500">Theo ngày ghi bút toán, kể cả điều chỉnh âm.</p><div className="mt-3 max-h-64 overflow-auto"><table className="w-full text-sm"><thead><tr><th className="text-left">Kỳ</th><th className="text-right">{admin?'Tiền thuê':'Thực nhận'}</th></tr></thead><tbody>{report.series.map(s=><tr className="border-t border-slate-100" key={s.period}><td className="py-2">{s.period}</td><td className="text-right tabular-nums">{formatMoney(money(s.totals))}</td></tr>)}</tbody></table>{!report.series.length&&<p className="mt-3 text-sm text-slate-500">Chưa có bút toán trong kỳ.</p>}</div></article>
    <article className="rounded-2xl border border-slate-200 bg-white p-5"><h3 className="font-semibold">Quyết toán theo xe</h3><div className="mt-3 max-h-64 overflow-auto"><table className="w-full text-sm"><thead><tr><th className="text-left">Xe</th><th className="text-right">{admin?'Tiền thuê':'Thực nhận'}</th></tr></thead><tbody>{report.vehicles.map(v=><tr className="border-t border-slate-100" key={v.vehicleId}><td className="py-2 break-all">{vehicleLabels[v.vehicleId]??v.vehicleId}</td><td className="text-right tabular-nums">{formatMoney(money(v.totals))}</td></tr>)}</tbody></table>{!report.vehicles.length&&<p className="mt-3 text-sm text-slate-500">Chưa có xe được quyết toán trong kỳ.</p>}</div></article></div>
  </section>
}
