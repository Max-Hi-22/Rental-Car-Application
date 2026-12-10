import '../../../shared/styles/adminWorkspace.css'
import './paymentPages.css'
import { SearchChoice } from '../../vehicle/components/VehicleSearchControls'
import { RefreshCw, Search } from 'lucide-react'
import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { EmptyState } from '../../../shared/components/EmptyState'
import { ErrorState } from '../../../shared/components/ErrorState'
import { LoadingState } from '../../../shared/components/LoadingState'
import type { PagedDto } from '../../../shared/types/api'
import type { PaymentTransactionDto, RefundDto } from '../../../shared/types/contracts'
import {
  PaymentKindValues,
  PaymentMethodValues,
  PaymentTransactionStatusValues,
  RefundMethodValues,
  RefundStatusValues,
  type PaymentKind,
  type PaymentMethod,
  type PaymentTransactionStatus,
  type RefundMethod,
  type RefundStatus,
} from '../../../shared/types/enums'
import { formatDateTime, formatMoney } from '../../../shared/utils/format'
import { paymentApi } from '../api/paymentApi'
import {
  applicationStatusText,
  button,
  field,
  panel,
  paymentErrorText,
  paymentKindText,
  paymentMethodText,
  refundMethodText,
  refundStatusText,
  secondary,
  transactionStatusText,
} from '../components/paymentHelpers'

export function PaymentAdminPage() {
  const [tab, setTab] = useState<'transactions' | 'refunds'>('transactions')
  const [reconcileBookingId, setReconcileBookingId] = useState('')
  const [reconcileKind, setReconcileKind] = useState<PaymentKind | ''>('')
  const [actionBusy, setActionBusy] = useState(false)
  const [actionNotice, setActionNotice] = useState('')
  const [actionError, setActionError] = useState('')

  // Transactions state
  const [txPage, setTxPage] = useState(1)
  const [txBookingId, setTxBookingId] = useState('')
  const [txStatus, setTxStatus] = useState<PaymentTransactionStatus | ''>('')
  const [txMethod, setTxMethod] = useState<PaymentMethod | ''>('')
  const [txData, setTxData] = useState<PagedDto<PaymentTransactionDto> | null>(null)
  const [txLoading, setTxLoading] = useState(false)
  const [txRevision, setTxRevision] = useState(0)

  // Refunds state
  const [rfPage, setRfPage] = useState(1)
  const [rfBookingId, setRfBookingId] = useState('')
  const [rfStatus, setRfStatus] = useState<RefundStatus | ''>('')
  const [rfMethod, setRfMethod] = useState<RefundMethod | ''>('')
  const [rfData, setRfData] = useState<PagedDto<RefundDto> | null>(null)
  const [rfLoading, setRfLoading] = useState(false)
  const [rfRevision, setRfRevision] = useState(0)

  const reloadCurrentTab = useCallback(() => {
    if (tab === 'transactions') {
      setTxRevision((n) => n + 1)
    } else {
      setRfRevision((n) => n + 1)
    }
  }, [tab])

  useEffect(() => {
    if (tab !== 'transactions') return
    let active = true
    Promise.resolve().then(async () => {
      if (!active) return
      setTxLoading(true)
      setActionError('')
      try {
        const res = await paymentApi.adminTransactions({
          bookingId: txBookingId.trim() || undefined,
          status: txStatus,
          method: txMethod,
          page: txPage,
        })
        if (!active) return
        setTxData(res)
      } catch (e) {
        if (!active) return
        setActionError(paymentErrorText(e))
      } finally {
        if (active) setTxLoading(false)
      }
    })
    return () => {
      active = false
    }
  }, [tab, txBookingId, txMethod, txPage, txStatus, txRevision])

  useEffect(() => {
    if (tab !== 'refunds') return
    let active = true
    Promise.resolve().then(async () => {
      if (!active) return
      setRfLoading(true)
      setActionError('')
      try {
        const res = await paymentApi.adminRefunds({
          bookingId: rfBookingId.trim() || undefined,
          status: rfStatus,
          method: rfMethod,
          page: rfPage,
        })
        if (!active) return
        setRfData(res)
      } catch (e) {
        if (!active) return
        setActionError(paymentErrorText(e))
      } finally {
        if (active) setRfLoading(false)
      }
    })
    return () => {
      active = false
    }
  }, [tab, rfBookingId, rfMethod, rfPage, rfStatus, rfRevision])

  async function handleReconcileBooking(e: React.FormEvent) {
    e.preventDefault()
    const id = reconcileBookingId.trim()
    if (!id) return
    setActionBusy(true)
    setActionError('')
    setActionNotice('')
    try {
      const result = await paymentApi.adminReconcileBooking(id, reconcileKind)
      setActionNotice(
        `Kết quả đối soát chuyến thuê ${id}: ${result.status}${
          result.transactionId ? ` · Mã giao dịch: ${result.transactionId}` : ''
        }`,
      )
      setTxRevision((n) => n + 1)
    } catch (err) {
      setActionError(paymentErrorText(err))
    } finally {
      setActionBusy(false)
    }
  }

  async function handleReconcileRefund(refundId: string) {
    setActionBusy(true)
    setActionError('')
    setActionNotice('')
    try {
      const res = await paymentApi.adminReconcileRefund(refundId)
      setActionNotice(
        `Đối soát hoàn tiền ${res.refundId}: ${refundStatusText[res.status] ?? res.status}`,
      )
      setRfRevision((n) => n + 1)
    } catch (err) {
      setActionError(paymentErrorText(err))
    } finally {
      setActionBusy(false)
    }
  }

  async function handleRetryRefund(refundId: string) {
    if (!window.confirm('Gửi lại yêu cầu hoàn tiền cho giao dịch này?')) return
    setActionBusy(true)
    setActionError('')
    setActionNotice('')
    try {
      await paymentApi.adminRetryRefund(refundId)
      setActionNotice(`Đã gửi lại yêu cầu hoàn tiền ${refundId}.`)
      setRfRevision((n) => n + 1)
    } catch (err) {
      setActionError(paymentErrorText(err))
    } finally {
      setActionBusy(false)
    }
  }

  return (
    <main className="mr-pay-page mr-pay-admin mr-admin-workspace mx-auto max-w-6xl space-y-5 p-6">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h1 className="text-2xl font-bold">Thanh toán và hoàn tiền</h1>
        <button type="button" className={secondary} onClick={reloadCurrentTab}>
          <RefreshCw size={15}/> Tải lại
        </button>
      </div>

      {actionError && <ErrorState message={actionError} />}
      {actionNotice && (
        <p role="status" className="rounded-lg border border-green-200 bg-green-50 p-3 text-sm text-green-800">
          {actionNotice}
        </p>
      )}

      {/* Manual booking reconciliation */}
      <form className={`${panel} mr-pay-toolbar mr-pay-reconcile`} onSubmit={(e) => void handleReconcileBooking(e)}>
        <div className="mr-pay-reconcile-heading">
          <h2 className="font-bold">Đối soát chuyến thuê</h2>
        </div>
        <label className="block text-sm">
          Mã chuyến thuê
          <span className="mr-pay-search"><Search size={16}/><input
            className={field}
            required
            placeholder="Nhập mã chuyến thuê"
            value={reconcileBookingId}
            onChange={(e) => setReconcileBookingId(e.target.value)}
          /></span>
        </label>
        <SearchChoice variant="field" label="Khoản thanh toán" value={reconcileKind} choices={[{value:'',label:'Tất cả (Ứng trước & Còn lại)'}, ...PaymentKindValues.map(value => ({value,label:paymentKindText[value]}))]} onChange={value => setReconcileKind(value as PaymentKind | '')}/>
        <div className="mr-pay-filter-actions">
          <button type="submit" className={button} disabled={actionBusy || !reconcileBookingId.trim()}>
            Đối soát ngay
          </button>
        </div>
      </form>

      {/* Tabs */}
      <div className="mr-pay-tabs">
        <button
          type="button"
          className={tab === 'transactions' ? button : secondary}
          onClick={() => setTab('transactions')}
        >
          Giao dịch thanh toán
        </button>
        <button
          type="button"
          className={tab === 'refunds' ? button : secondary}
          onClick={() => setTab('refunds')}
        >
          Yêu cầu hoàn tiền
        </button>
      </div>

      {tab === 'transactions' ? (
        <div className="space-y-4">
          <div className={`${panel} mr-pay-toolbar mr-pay-admin-filter`}>
            <label className="block text-sm">
              Mã chuyến thuê
              <input
                className={field}
                value={txBookingId}
                onChange={(e) => {
                  setTxBookingId(e.target.value)
                  setTxPage(1)
                }}
              />
            </label>
            <SearchChoice variant="field" label="Trạng thái" value={txStatus} choices={[{value:'',label:'Tất cả'}, ...PaymentTransactionStatusValues.map(value => ({value,label:transactionStatusText[value]}))]} onChange={value => {
                  setTxStatus(value as PaymentTransactionStatus | '')
                  setTxPage(1)
                }}/>
            <SearchChoice variant="field" label="Phương thức" value={txMethod} choices={[{value:'',label:'Tất cả'}, ...PaymentMethodValues.map(value => ({value,label:paymentMethodText[value]}))]} onChange={value => {
                  setTxMethod(value as PaymentMethod | '')
                  setTxPage(1)
                }}/>
          </div>

          {txLoading && <LoadingState />}
          {txData && !txLoading && (
            <>
              <p className="text-sm text-slate-600">Tổng cộng {txData.totalItems} giao dịch</p>
              {txData.items.length === 0 ? (
                <EmptyState message="Không có giao dịch nào." />
              ) : (
                <div className="mr-pay-table-wrap"><table className="mr-pay-table">
                  <thead><tr><th>Chuyến thuê</th><th>Khoản thanh toán</th><th>Trạng thái</th><th>Số tiền</th><th>Thời gian</th><th>Chi tiết</th></tr></thead>
                  <tbody>{txData.items.map(tx => <tr key={tx.transactionId}>
                    <td><details className="mr-pay-id"><summary title={tx.bookingId}>{tx.bookingId.slice(0, 8)}…</summary><p>Chuyến thuê: {tx.bookingId}</p><p>Giao dịch: {tx.transactionId}</p></details></td>
                    <td><strong>{paymentKindText[tx.paymentKind]}</strong><span>{tx.paymentMethod === 'VNPAY' ? (tx.isSimulated ? 'VNPAY (mô phỏng)' : 'VNPAY') : paymentMethodText[tx.paymentMethod]}</span></td>
                    <td><span className="mr-pay-status" data-status={tx.transactionStatus}>{transactionStatusText[tx.transactionStatus]}</span><span>{applicationStatusText[tx.applicationStatus]}</span></td>
                    <td className="mr-pay-money">{formatMoney(tx.amount)}</td><td>{formatDateTime(tx.recordedAt)}</td>
                    <td><Link className={secondary} to={`/admin/bookings/${tx.bookingId}`}>Xem chuyến</Link></td>
                  </tr>)}</tbody>
                </table></div>
              )}

              <nav aria-label="Phân trang" className="flex items-center justify-between gap-3">
                <button
                  type="button"
                  className={secondary}
                  disabled={txPage <= 1}
                  onClick={() => setTxPage((p) => p - 1)}
                >
                  Trước
                </button>
                <span>
                  Trang {txPage} / {Math.max(txData.totalPages, 1)}
                </span>
                <button
                  type="button"
                  className={secondary}
                  disabled={txPage >= txData.totalPages}
                  onClick={() => setTxPage((p) => p + 1)}
                >
                  Sau
                </button>
              </nav>
            </>
          )}
        </div>
      ) : (
        <div className="space-y-4">
          <div className={`${panel} mr-pay-toolbar mr-pay-admin-filter`}>
            <label className="block text-sm">
              Mã chuyến thuê
              <input
                className={field}
                value={rfBookingId}
                onChange={(e) => {
                  setRfBookingId(e.target.value)
                  setRfPage(1)
                }}
              />
            </label>
            <SearchChoice variant="field" label="Trạng thái hoàn tiền" value={rfStatus} choices={[{value:'',label:'Tất cả'}, ...RefundStatusValues.map(value => ({value,label:refundStatusText[value]}))]} onChange={value => {
                  setRfStatus(value as RefundStatus | '')
                  setRfPage(1)
                }}/>
            <SearchChoice variant="field" label="Phương thức hoàn" value={rfMethod} choices={[{value:'',label:'Tất cả'}, ...RefundMethodValues.map(value => ({value,label:refundMethodText[value]}))]} onChange={value => {
                  setRfMethod(value as RefundMethod | '')
                  setRfPage(1)
                }}/>
          </div>

          {rfLoading && <LoadingState />}
          {rfData && !rfLoading && (
            <>
              <p className="text-sm text-slate-600">Tổng cộng {rfData.totalItems} yêu cầu hoàn tiền</p>
              {rfData.items.length === 0 ? (
                <EmptyState message="Không có yêu cầu hoàn tiền nào." />
              ) : (
                <div className="space-y-3">
                  {rfData.items.map((rf) => (
                    <article key={rf.refundId} className={`${panel} mr-pay-settlement-card`}>
                      <div className="flex flex-wrap items-center justify-between gap-2">
                        <div>
                          <h3 className="font-bold">
                            {refundMethodText[rf.refundMethod]} · {refundStatusText[rf.refundStatus]}
                          </h3>
                          <p className="break-all text-xs text-slate-500">
                            Hoàn tiền: {rf.refundId} · Chuyến thuê: {rf.bookingId}
                          </p>
                        </div>
                        <span className="text-lg font-bold">{formatMoney(rf.amount)}</span>
                      </div>
                      <p className="text-sm">Lý do: {rf.reasonCode}</p>
                      <p className="text-xs text-slate-500">
                        Tạo lúc: {formatDateTime(rf.createdAt)}
                        {rf.refundedAt ? ` · Hoàn lúc: ${formatDateTime(rf.refundedAt)}` : ''}
                      </p>
                      <div className="flex flex-wrap gap-2 pt-1">
                        {(rf.refundStatus === 'PENDING' || rf.refundStatus === 'UNKNOWN') && (
                          <button
                            type="button"
                            className={secondary}
                            disabled={actionBusy}
                            onClick={() => void handleReconcileRefund(rf.refundId)}
                          >
                            Đối soát hoàn tiền
                          </button>
                        )}
                        {rf.refundStatus === 'FAILED' && (
                          <button
                            type="button"
                            className={button}
                            disabled={actionBusy}
                            onClick={() => void handleRetryRefund(rf.refundId)}
                          >
                            Gửi lại hoàn tiền
                          </button>
                        )}
                        <Link className={secondary} to={`/admin/bookings/${rf.bookingId}`}>
                          Xem chuyến thuê
                        </Link>
                      </div>
                    </article>
                  ))}
                </div>
              )}

              <nav aria-label="Phân trang" className="flex items-center justify-between gap-3">
                <button
                  type="button"
                  className={secondary}
                  disabled={rfPage <= 1}
                  onClick={() => setRfPage((p) => p - 1)}
                >
                  Trước
                </button>
                <span>
                  Trang {rfPage} / {Math.max(rfData.totalPages, 1)}
                </span>
                <button
                  type="button"
                  className={secondary}
                  disabled={rfPage >= rfData.totalPages}
                  onClick={() => setRfPage((p) => p + 1)}
                >
                  Sau
                </button>
              </nav>
            </>
          )}
        </div>
      )}
    </main>
  )
}