import './bookingPages.css'
import { overallPaymentStatusText } from '../../payment/components/paymentHelpers'
import { useCallback, useEffect, useRef, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { ApiClientError } from '../../../shared/api/apiClient'
import { formatDateTime, formatMoney } from '../../../shared/utils/format'
import type { CancellationEstimateDto } from '../../../shared/types/contracts'
import { bookingApi } from '../api/bookingApi'
import { ErrorNotice, Status } from '../components/bookingUi'
import {
  button,
  secondary,
  panel,
  field,
  errorText,
  statusText,
} from '../components/bookingHelpers'
import { useLoad } from '../components/useBookingLoad'
import { QuoteAmounts } from './BookingCheckoutPage'
import { BookingReviewPanel } from '../components/BookingReviewPanel'
import { BookingExceptionPanel } from '../components/BookingExceptionPanel'
import { BookingReturnPanel } from '../components/BookingReturnPanel'
import type { BookingDetailDto, BookingView } from '../types/bookingTypes'
import { useConfirmDialog } from '../../../shared/components/useConfirmDialog'
import { CancellationPolicyNotice } from '../components/CancellationPolicyNotice'
import { BookingPaymentPanel } from '../../payment/components/BookingPaymentPanel'

function waitingForTripStart(booking: BookingDetailDto) {
  return booking.tripFlowVersion === 2 && Boolean(booking.pickupReadyAt) &&
    booking.bookingStatus === 'CONFIRMED' && booking.paymentStatus === 'FULLY_PAID' && !booking.hasBlockingException
}

export function BookingDetailPage({ view }: { view: BookingView }) {
  const { bookingId = '' } = useParams()
  const [revision, setRevision] = useState(0)

  const load = useCallback(
    (signal: AbortSignal) => bookingApi.detail(bookingId, signal),
    [bookingId]
  )

  // Refresh only the data while waiting; do not unmount the booking or its forms.
  const state = useLoad(load, revision, waitingForTripStart)
  const reload = useCallback(() => setRevision(n => n + 1), [])

  return (
    <main className="mr-bk-page mx-auto max-w-5xl space-y-5 p-6">
      <Link
        className="text-blue-700 underline"
        to={view === 'renter' ? '/my-bookings' : `/${view}/bookings`}
      >
        ← Danh sách chuyến thuê
      </Link>

      <ErrorNotice error={state.error} />
      {state.pollExhausted && state.data && waitingForTripStart(state.data) && (
        <div className="rounded-lg border border-amber-200 bg-amber-50 p-3 text-sm text-amber-900">
          Đã thanh toán đủ nhưng chuyến thuê chưa bắt đầu. Xe có thể vẫn đang được thuê ở chuyến khác hoặc chưa đủ điều kiện bàn giao. Hệ thống đã tạm dừng tự kiểm tra trạng thái.
          <button type="button" className={`${secondary} ml-2`} onClick={reload}>Cập nhật trạng thái</button>
        </div>
      )}

      {state.loading && (
        <p role="status">Đang tải chuyến thuê…</p>
      )}

      {state.data && (
        <DetailContent
          key={`${bookingId}-${revision}`}
          booking={state.data}
          view={view}
          reload={reload}
        />
      )}
    </main>
  )
}

function DetailContent({
  booking: b,
  view,
  reload,
}: {
  booking: BookingDetailDto
  view: BookingView
  reload: () => void
}) {
  const { confirm, dialog } = useConfirmDialog()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [reason, setReason] = useState('')
  const [cancelReason, setCancelReason] = useState('')

  const [estimate, setEstimate] =
    useState<CancellationEstimateDto | null>(null)

  const [ack, setAck] = useState(false)

  const keys = useRef(new Map<string, string>())
  const inFlight = useRef(false)

  async function run(
    action: () => Promise<unknown>,
    refresh = true
  ) {
    if (inFlight.current) return

    inFlight.current = true
    setBusy(true)
    setError('')

    try {
      await action()

      if (refresh) {
        reload()
      }
    } catch (e) {
      setError(errorText(e))
    } finally {
      inFlight.current = false
      setBusy(false)
    }
  }

  async function cancel() {
    if (!estimate) return

    try {
      await bookingApi.cancel(
        b.bookingId,
        cancelReason,
        estimate,
        ack
      )
    } catch (e) {
      if (
        e instanceof ApiClientError &&
        e.errors.some(
          x => x.code === 'CANCELLATION_ESTIMATE_CHANGED'
        )
      ) {
        setEstimate(null)
        setAck(false)

        try {
          setEstimate(
            await bookingApi.estimate(b.bookingId)
          )
        } catch (refreshError) {
          throw new Error(
            'Dự kiến phí hủy đã thay đổi. Vui lòng tải lại trước khi xác nhận.',
            { cause: refreshError }
          )
        }

        throw new Error(
          'Dự kiến phí hủy đã thay đổi. Hãy kiểm tra và xác nhận lại.',
          { cause: e }
        )
      }

      throw e
    }
  }

  function respond(accept: boolean) {
    const identity = accept
      ? 'accept'
      : `reject:${reason.trim()}`

    let key = keys.current.get(identity)

    if (!key) {
      key = crypto.randomUUID()
      keys.current.set(identity, key)
    }

    return bookingApi.respond(
      b.bookingId,
      accept,
      reason.trim(),
      key
    )
  }

  const renter =
    view === 'renter' && b.renterId !== null

  const owner =
    view === 'owner' && b.ownerId !== null

  return (
    <>
      {dialog}
      {/* Booking information */}
      <section className={panel}>
        <div className="flex flex-wrap items-center justify-between gap-2">
          <h1 className="text-2xl font-bold">
            {b.vehicleName}
          </h1>

          <Status value={b.bookingStatus} />
        </div>

        <p className="break-all text-sm text-slate-500">
          {b.bookingId}
        </p>

        <p>
          {formatDateTime(b.scheduledStartAt)}
          {' – '}
          {formatDateTime(b.scheduledEndAt)}
        </p>

        <p>
          Hạn phản hồi: {formatDateTime(b.responseDeadlineAt)}
        </p>

        {b.holdExpiresAt && (
          <p>
            Hạn giữ xe: {formatDateTime(b.holdExpiresAt)}
          </p>
        )}

        {b.bookingStatus === 'ACCEPTED' &&
          b.holdExpiresAt && (
            <HoldCountdown deadline={b.holdExpiresAt} />
          )}

        {b.hasBlockingException && (
          <p className="font-semibold text-red-700">
            Có sự cố đang chặn chuyến thuê.
          </p>
        )}

        {b.vehicleSnapshot.licensePlate && (
          <p>
            Biển số: {b.vehicleSnapshot.licensePlate}
          </p>
        )}

        {b.pickupAddress && (
          <p>
            Địa điểm nhận xe: {b.pickupAddress}
          </p>
        )}

        {b.participantContact && (
          <div>
            <p>{b.participantContact.displayName}</p>
            <p>{b.participantContact.phone}</p>
            <p className="break-all">
              {b.participantContact.email}
            </p>
          </div>
        )}

        <button
          className={secondary}
          onClick={reload}
        >
          Cập nhật trạng thái
        </button>
      </section>

      {/* Payment information */}
      <section className={panel}>
        <h2 className="text-xl font-bold">
          Thông tin thanh toán
        </h2>

        <QuoteAmounts quote={b.priceSnapshot} />

        <p>
          Trạng thái: {overallPaymentStatusText[b.paymentSummary.paymentStatus] ?? b.paymentSummary.paymentStatus}
        </p>

        <p>
          Số tiền còn phải thanh toán:{' '}
          {formatMoney(
            b.paymentSummary.outstandingAmount
          )}
        </p>

        <p>
          Phí hủy:{' '}
          {formatMoney(
            b.paymentSummary.cancellationFeeAmount
          )}
          {' · '}
          Đã hoàn:{' '}
          {formatMoney(
            b.paymentSummary.refundAmount
          )}
        </p>

        <p>
          Đang chờ hoàn:{' '}
          {formatMoney(
            b.paymentSummary.refundPendingAmount
          )}
        </p>

        {b.paymentSummary.isSimulated && (
          <p className="text-amber-800">
            Giao dịch mô phỏng (không thu tiền).
          </p>
        )}

        <BookingPaymentPanel
          bookingId={b.bookingId}
          tripFlowVersion={b.tripFlowVersion}
          isRenter={renter}
          allowedActions={b.allowedActions}
          initialSummary={b.paymentSummary}
          onPaymentUpdated={reload}
        />
      </section>

      {/* Booking actions */}
      <section className={panel}>
        <h2 className="text-xl font-bold">
          Quản lý chuyến thuê
        </h2>

        <ErrorNotice error={error} />

        {renter && (b.allowedActions.includes('DEMO_START_TRIP') ||
          b.allowedActions.includes('DEMO_COMPLETE_TRIP')) && (
          <div className="space-y-3 rounded-xl border border-amber-200 bg-amber-50 p-4">
            <h3 className="font-semibold text-amber-900">Mô phỏng lịch nhận và trả xe</h3>
            <p className="text-sm text-amber-900">
              Lịch thuê đã đặt không thay đổi.
            </p>
            {b.allowedActions.includes('DEMO_START_TRIP') && (
              <button className={button} disabled={busy} onClick={async () => {
                if (await confirm((b.tripFlowVersion ?? 1) >= 2 ? 'Mô phỏng đến giờ nhận xe để mở thanh toán phần còn lại?' : 'Mô phỏng đến giờ nhận xe và bắt đầu chuyến thuê?')) {
                  void run(() => bookingApi.simulateTrip(b.bookingId, true))
                }
              }}>{(b.tripFlowVersion ?? 1) >= 2 ? 'Đến thời điểm nhận xe (mô phỏng)' : 'Bắt đầu chuyến thuê (mô phỏng)'}</button>
            )}
            {b.allowedActions.includes('DEMO_COMPLETE_TRIP') && (
              <button className={button} disabled={busy} onClick={async () => {
                if (await confirm((b.tripFlowVersion ?? 1) >= 2 ? 'Mô phỏng đến giờ trả xe để chủ xe xác nhận hoàn thành?' : 'Mô phỏng kết thúc chuyến thuê để mở thanh toán phần còn lại?')) {
                  void run(() => bookingApi.simulateTrip(b.bookingId, false))
                }
              }}>{(b.tripFlowVersion ?? 1) >= 2 ? 'Đến thời điểm trả xe (mô phỏng)' : 'Hoàn thành chuyến thuê (mô phỏng)'}</button>
            )}
          </div>
        )}

        <BookingReturnPanel booking={b} view={view} reload={reload}/>

        {/* Accept booking */}
        {owner && b.allowedActions.includes('ACCEPT') && (
          <button
            className={button}
            disabled={busy}
            onClick={async () => {
              if (
                await confirm(
                  'Chấp nhận yêu cầu và giữ lịch xe?'
                )
              ) {
                void run(() => respond(true))
              }
            }}
          >
            Chấp nhận yêu cầu
          </button>
        )}

        {/* Reject booking */}
        {owner && b.allowedActions.includes('REJECT') && (
          <form
            className="space-y-2"
            onSubmit={async e => {
              e.preventDefault()

              if (
                await confirm(
                  'Từ chối yêu cầu này?'
                )
              ) {
                void run(() => respond(false))
              }
            }}
          >
            <label className="block">
              Lý do từ chối

              <textarea
                className={field}
                required
                maxLength={1000}
                value={reason}
                onChange={e =>
                  setReason(e.target.value)
                }
              />
            </label>

            <button
              className={secondary}
              disabled={busy || !reason.trim()}
            >
              Từ chối
            </button>
          </form>
        )}

        {/* Cancel booking */}
        {(renter || owner) &&
          b.allowedActions.includes('CANCEL') && (
            <>
              <button
                className={secondary}
                disabled={busy}
                onClick={() =>
                  void run(async () => {
                    setEstimate(null)
                    setAck(false)

                    setEstimate(
                      await bookingApi.estimate(
                        b.bookingId
                      )
                    )
                  }, false)
                }
              >
                Xem phí hủy và hoàn tiền dự kiến
              </button>

              {estimate && (
                <form
                  className="space-y-3 rounded-lg bg-amber-50 p-4"
                  onSubmit={async e => {
                    e.preventDefault()

                    if (
                      await confirm(
                        'Xác nhận hủy chuyến thuê?'
                      )
                    ) {
                      void run(cancel)
                    }
                  }}
                >
                  <p>
                    Phí hủy:{' '}
                    {formatMoney(
                      estimate.cancellationFeeAmount
                    )}
                  </p>

                  <p>
                    Hoàn dự kiến:{' '}
                    {formatMoney(
                      estimate.estimatedRefundAmount
                    )}
                  </p>

                  <p className="text-sm">
                    Tính lúc{' '}
                    {formatDateTime(
                      estimate.calculatedAt
                    )}

                  </p>

                  <CancellationPolicyNotice version={estimate.cancellationPolicyVersion}/>
                  {estimate.isProvisional && (
                    <label className="flex gap-2">
                      <input
                        type="checkbox"
                        checked={ack}
                        onChange={e =>
                          setAck(e.target.checked)
                        }
                      />

                      Tôi hiểu số tiền có thể thay đổi
                      sau đối soát.
                    </label>
                  )}

                  <label className="block">
                    Lý do hủy

                    <textarea
                      className={field}
                      required
                      maxLength={1000}
                      value={cancelReason}
                      onChange={e =>
                        setCancelReason(e.target.value)
                      }
                    />
                  </label>

                  <button
                    className={button}
                    disabled={
                      busy ||
                      !estimate.canCancel ||
                      !cancelReason.trim() ||
                      (estimate.isProvisional && !ack)
                    }
                  >
                    Xác nhận hủy
                  </button>
                </form>
              )}
            </>
          )}

        {!b.allowedActions.length && (
          <p>
            Chuyến thuê hiện không cần xử lý thêm.
          </p>
        )}
      </section>

      {/* Booking status history */}
      <section className={panel}>
        <h2 className="text-xl font-bold">
          Lịch sử trạng thái
        </h2>

        <ol className="space-y-3">
          {b.statusHistory.map((h, i) => (
            <li
              key={`${h.recordedAt}-${i}`}
              className="border-l-2 border-blue-200 pl-3"
            >
              <p>
                {statusText[h.newStatus] ?? h.newStatus}
                {' · '}
                {formatDateTime(h.effectiveAt)}
              </p>

              <p className="text-sm text-slate-600">
                {h.transitionSource}{' '}
                {h.reasonCode === 'DEMO_SCHEDULED_START' ? 'Bắt đầu chuyến thuê (mô phỏng)' : h.reasonCode === 'DEMO_SCHEDULED_END' ? 'Hoàn thành chuyến thuê (mô phỏng)' : h.reasonCode ?? ''}
              </p>
            </li>
          ))}
        </ol>
      </section>

      {/* Booking exceptions */}
      <BookingExceptionPanel
        booking={b}
        view={view}
        reload={reload}
      />

      {/* Booking reviews */}
      <BookingReviewPanel
        booking={b}
        view={view}
        reload={reload}
      />
    </>
  )
}

/* Reservation countdown */
function HoldCountdown({
  deadline,
}: {
  deadline: string
}) {
  const [now, setNow] = useState(() => Date.now())

  useEffect(() => {
    const timer = window.setInterval(
      () => setNow(Date.now()),
      1000
    )

    return () => window.clearInterval(timer)
  }, [])

  const seconds = Math.max(
    0,
    Math.ceil((Date.parse(deadline) - now) / 1000)
  )

  return (
    <p className="font-semibold text-amber-800">
      {seconds > 0
        ? `Còn ${Math.floor(seconds / 60)} phút ${seconds % 60} giây`
        : 'Đã đến hạn giữ xe. Cập nhật trạng thái để xem kết quả đối soát.'}
    </p>
  )
}