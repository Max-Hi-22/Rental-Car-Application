import { useCallback, useRef, useState } from 'react'
import type { FormEvent, ReactNode } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import type { VehicleUpsertRequest, VehicleDocumentDto, UnavailablePeriodDto } from '../../../shared/types/contracts'
import { VehicleTypeValues, TransmissionTypeValues, FuelTypeValues, VehicleDocumentTypeValues, ApprovalStatusValues, ListingStatusValues } from '../../../shared/types/enums'
import { formatMoney, formatDateTime } from '../../../shared/utils/format'
import { field, button, secondary, panel, errorText, toVietnamUtc } from '../../booking/components/bookingHelpers'
import { useLoad } from '../../booking/components/useBookingLoad'
import { ErrorNotice, Pagination } from '../../booking/components/bookingUi'
import { vehicleApi, vehicleRequest, jsonBody, queryString, downloadPrivateVehicleFile } from '../vehicleApi'
import type { OwnerVehicleDto, VehicleView } from '../vehicleApi'

const emptyVehicle: VehicleUpsertRequest = {
  licensePlate: '',
  brand: '',
  model: '',
  manufactureYear: new Date().getFullYear(),
  vehicleType: 'SEDAN',
  transmissionType: 'AUTOMATIC',
  fuelType: 'GASOLINE',
  seatingCapacity: 5,
  hourlyRate: 0,
  dailyRate: 0,
  provinceCode: '',
  districtName: '',
  pickupAddress: '',
  description: '',
  inspectionRequired: true,
  version: null
}

function SelectField({
  label,
  value,
  values,
  change,
  all = false
}: {
  label: string
  value: string
  values: readonly string[]
  change: (v: string) => void
  all?: boolean
}) {
  return (
    <label className="block">
      {label}
      <select
        className={field}
        value={value}
        onChange={e => change(e.target.value)}
      >
        {all && <option value="">Tất cả</option>}

        {values.map(x => (
          <option key={x} value={x}>
            {x}
          </option>
        ))}
      </select>
    </label>
  )
}

function useAction(onSuccess: () => void) {
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const pending = useRef(false)

  async function run(
    work: () => Promise<unknown>,
    refresh = true
  ) {
    if (pending.current) return

    pending.current = true
    setBusy(true)
    setError('')

    try {
      await work()

      if (refresh) {
        onSuccess()
      }
    } catch (e) {
      setError(errorText(e))
    } finally {
      pending.current = false
      setBusy(false)
    }
  }

  return { busy, error, run }
}

function Section({
  title,
  children
}: {
  title: string
  children: ReactNode
}) {
  return (
    <section className={panel}>
      <h2 className="text-xl font-bold">{title}</h2>
      {children}
    </section>
  )
}

export function VehicleManagementList({
  view
}: {
  view: VehicleView
}) {
  const [q, setQ] = useState('')
  const [approval, setApproval] = useState('')
  const [listing, setListing] = useState('')
  const [ownerId, setOwnerId] = useState('')
  const [query, setQuery] = useState('')
  const [page, setPage] = useState(1)

  const load = useCallback(
    (signal: AbortSignal) =>
      vehicleApi.list(
        view,
        `${queryString({ page, pageSize: 20 })}${query}`,
        signal
      ),
    [view, page, query]
  )

  const state = useLoad(load)

  return (
    <main className="mx-auto max-w-6xl space-y-4 p-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="text-3xl font-bold">
          {view === 'owner' ? 'Xe của tôi' : 'Quản lý phương tiện'}
        </h1>

        {view === 'owner' && (
          <Link className={button} to="/owner/vehicles/new">
            + Thêm xe
          </Link>
        )}
      </div>

      <form
        className={panel}
        onSubmit={e => {
          e.preventDefault()

          setQuery(
            `&${queryString({
              q,
              approvalStatus: approval,
              listingStatus: listing,
              ownerId: view === 'admin' ? ownerId : undefined
            }).slice(1)}`
          )

          setPage(1)
        }}
      >
        <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
          <label>
            Từ khóa
            <input
              className={field}
              value={q}
              onChange={e => setQ(e.target.value)}
            />
          </label>

          <SelectField
            label="Duyệt hồ sơ"
            value={approval}
            values={ApprovalStatusValues}
            change={setApproval}
            all
          />

          <SelectField
            label="Hiển thị"
            value={listing}
            values={ListingStatusValues}
            change={setListing}
            all
          />

          {view === 'admin' && (
            <label>
              ID Owner
              <input
                className={field}
                value={ownerId}
                onChange={e => setOwnerId(e.target.value)}
              />
            </label>
          )}
        </div>

        <button className={button}>Lọc</button>
      </form>

      <ErrorNotice error={state.error} />

      {state.loading && <p>Đang tải…</p>}

      {state.data && (
        <>
          <div className="grid gap-4 md:grid-cols-2">
            {state.data.items.map(v => (
              <article className={panel} key={v.vehicleId}>
                <div className="flex flex-wrap justify-between gap-2">
                  <h2 className="text-xl font-bold">
                    {v.information.brand} {v.information.model}
                  </h2>

                  <span className="rounded bg-slate-100 px-2 py-1 text-xs">
                    {v.approvalStatus} · {v.listingStatus}
                  </span>
                </div>

                <p>
                  {v.information.licensePlate} · {v.information.districtName}
                </p>

                <p>
                  {formatMoney(v.information.hourlyRate)}/giờ ·{' '}
                  {formatMoney(v.information.dailyRate)}/ngày
                </p>

                <p>
                  {v.images.length} ảnh · {v.documents.length} phiên bản giấy tờ
                </p>

                <Link
                  className={secondary}
                  to={`/${view}/vehicles/${v.vehicleId}`}
                >
                  Chi tiết
                </Link>
              </article>
            ))}
          </div>

          {state.data.items.length === 0 && (
            <p>Không có phương tiện phù hợp.</p>
          )}

          <Pagination
            page={page}
            total={state.data.totalPages}
            change={setPage}
          />
        </>
      )}
    </main>
  )
}

export function VehicleFormPage() {
  const { vehicleId } = useParams()

  const load = useCallback(
    (signal: AbortSignal) =>
      vehicleId
        ? vehicleApi.privateDetail('owner', vehicleId, signal)
        : Promise.resolve(null),
    [vehicleId]
  )

  const state = useLoad(load)

  return (
    <main className="mx-auto max-w-4xl space-y-4 p-5">
      <Link
        className="text-blue-700 underline"
        to="/owner/vehicles"
      >
        ← Xe của tôi
      </Link>

      <h1 className="text-3xl font-bold">
        {vehicleId ? 'Chỉnh sửa xe' : 'Tạo xe mới'}
      </h1>

      <ErrorNotice error={state.error} />

      {state.loading ? (
        <p>Đang tải…</p>
      ) : (
        !state.error && (
          <VehicleForm
            key={vehicleId ?? 'new'}
            initial={state.data?.information ?? emptyVehicle}
            id={vehicleId}
          />
        )
      )}
    </main>
  )
}

function VehicleForm({
  initial,
  id
}: {
  initial: VehicleUpsertRequest
  id?: string
}) {
  const [data, setData] = useState(initial)
  const navigate = useNavigate()
  const action = useAction(() => {})

  function change<K extends keyof VehicleUpsertRequest>(
    key: K,
    value: VehicleUpsertRequest[K]
  ) {
    setData(old => ({
      ...old,
      [key]: value
    }))
  }

  const textFields = [
    ['licensePlate', 'Biển số', 24],
    ['brand', 'Hãng xe', 80],
    ['model', 'Dòng xe', 80],
    ['provinceCode', 'Mã tỉnh/thành', 20],
    ['districtName', 'Quận/huyện', 100],
    ['pickupAddress', 'Địa chỉ nhận xe', 250]
  ] as const

  const numberFields = [
    ['manufactureYear', 'Năm sản xuất', 1950, new Date().getFullYear() + 1],
    ['seatingCapacity', 'Số ghế', 2, 9],
    ['hourlyRate', 'Giá giờ (VND)', 1, 9000000000],
    ['dailyRate', 'Giá ngày (VND)', 1, 9000000000]
  ] as const

  return (
    <form
      className={panel}
      onSubmit={e => {
        e.preventDefault()

        void action.run(async () => {
          const saved = await vehicleApi.save(id, data)
          navigate(`/owner/vehicles/${saved.vehicleId}`)
        })
      }}
    >
      <div className="grid gap-3 sm:grid-cols-2">
        {textFields.map(([k, l, max]) => (
          <label key={k}>
            {l}
            <input
              className={field}
              required
              maxLength={max}
              value={data[k]}
              onChange={e => change(k, e.target.value)}
            />
          </label>
        ))}

        {numberFields.map(([k, l, min, max]) => (
          <label key={k}>
            {l}
            <input
              className={field}
              required
              type="number"
              step="1"
              min={min}
              max={max}
              value={data[k]}
              onChange={e => change(k, Number(e.target.value))}
            />
          </label>
        ))}

        <SelectField
          label="Loại xe"
          value={data.vehicleType}
          values={VehicleTypeValues}
          change={v =>
            change('vehicleType', v as VehicleUpsertRequest['vehicleType'])
          }
        />

        <SelectField
          label="Hộp số"
          value={data.transmissionType}
          values={TransmissionTypeValues}
          change={v =>
            change(
              'transmissionType',
              v as VehicleUpsertRequest['transmissionType']
            )
          }
        />

        <SelectField
          label="Nhiên liệu"
          value={data.fuelType}
          values={FuelTypeValues}
          change={v =>
            change('fuelType', v as VehicleUpsertRequest['fuelType'])
          }
        />
      </div>

      <label className="block">
        Mô tả
        <textarea
          className={field}
          required
          maxLength={2000}
          value={data.description}
          onChange={e => change('description', e.target.value)}
        />
      </label>

      <label className="flex gap-2">
        <input
          type="checkbox"
          checked={data.inspectionRequired}
          onChange={e => change('inspectionRequired', e.target.checked)}
        />
        Cần giấy đăng kiểm (nếu miễn phải được Admin xác nhận)
      </label>

      <ErrorNotice error={action.error} />

      <button className={button} disabled={action.busy}>
        Lưu thông tin
      </button>
    </form>
  )
}

export function VehicleManagementDetail({
  view
}: {
  view: VehicleView
}) {
  const { vehicleId = '' } = useParams()
  const [revision, setRevision] = useState(0)

  const load = useCallback(
    (signal: AbortSignal) =>
      vehicleApi.privateDetail(view, vehicleId, signal),
    [view, vehicleId]
  )

  const state = useLoad(load, revision)

  return (
    <main className="mx-auto max-w-5xl space-y-4 p-5">
      <Link
        className="text-blue-700 underline"
        to={`/${view}/vehicles`}
      >
        ← Danh sách xe
      </Link>

      <ErrorNotice error={state.error} />

      {state.loading && <p>Đang tải…</p>}

      {state.data && (
        <ManagementContent
          key={`${vehicleId}-${revision}`}
          v={state.data}
          view={view}
          reload={() => setRevision(n => n + 1)}
        />
      )}
    </main>
  )
}

function ManagementContent({
  v,
  view,
  reload
}: {
  v: OwnerVehicleDto
  view: VehicleView
  reload: () => void
}) {
  const action = useAction(reload)
  const [reason, setReason] = useState('')
  const [publish, setPublish] = useState(true)

  const owner = view === 'owner'

  const editable =
    owner &&
    v.listingStatus !== 'DELETED' &&
    v.listingStatus !== 'SUSPENDED' &&
    v.approvalStatus !== 'PENDING'

  function transition(name: string, body?: unknown) {
    if (window.confirm('Xác nhận thao tác?')) {
      void action.run(() =>
        vehicleApi.action(view, v.vehicleId, name, body)
      )
    }
  }

  return (
    <>
      <Section title={`${v.information.brand} ${v.information.model}`}>
        <p>
          {v.approvalStatus} · {v.listingStatus}
        </p>

        <p>
          {v.information.licensePlate} · {v.information.pickupAddress}
        </p>

        <p>
          {v.information.manufactureYear} ·{' '}
          {v.information.seatingCapacity} chỗ ·{' '}
          {v.information.transmissionType} ·{' '}
          {v.information.fuelType}
        </p>

        <p>
          {formatMoney(v.information.hourlyRate)}/giờ ·{' '}
          {formatMoney(v.information.dailyRate)}/ngày
        </p>

        <p>{v.information.description}</p>

        {v.approvalReason && (
          <p className="text-amber-800">
            Lý do: {v.approvalReason}
          </p>
        )}

        {editable && (
          <Link
            className={secondary}
            to={`/owner/vehicles/${v.vehicleId}/edit`}
          >
            Chỉnh sửa
          </Link>
        )}
      </Section>

      <Section title="Trạng thái hồ sơ">
        <ErrorNotice error={action.error} />

        <div className="flex flex-wrap gap-2">
          {editable &&
            ['DRAFT', 'REJECTED'].includes(v.approvalStatus) && (
              <>
                <label className="flex items-center gap-2">
                  <input
                    type="checkbox"
                    checked={publish}
                    onChange={e => setPublish(e.target.checked)}
                  />
                  Đăng công khai khi duyệt
                </label>

                <button
                  className={button}
                  disabled={action.busy}
                  onClick={() =>
                    transition('submit-review', {
                      publishOnApproval: publish
                    })
                  }
                >
                  Gửi duyệt
                </button>
              </>
            )}

          {owner && v.listingStatus === 'ACTIVE' && (
            <button
              className={secondary}
              disabled={action.busy}
              onClick={() => transition('hide')}
            >
              Ẩn xe
            </button>
          )}

          {owner &&
            v.listingStatus === 'HIDDEN' &&
            v.approvalStatus === 'APPROVED' && (
              <button
                className={secondary}
                disabled={action.busy}
                onClick={() => transition('restore')}
              >
                Khôi phục
              </button>
            )}

          {owner &&
            v.listingStatus !== 'DELETED' &&
            v.listingStatus !== 'SUSPENDED' && (
              <button
                className={secondary}
                disabled={action.busy}
                onClick={() => transition('delete')}
              >
                Xóa xe
              </button>
            )}
        </div>

        {view === 'admin' && v.listingStatus !== 'DELETED' && (
          <>
            <label>
              Lý do quản trị
              <textarea
                className={field}
                maxLength={1000}
                value={reason}
                onChange={e => setReason(e.target.value)}
              />
            </label>

            <button
              className={secondary}
              disabled={action.busy || !reason.trim()}
              onClick={() =>
                transition(
                  v.listingStatus === 'SUSPENDED'
                    ? 'reinstate'
                    : 'suspend',
                  { reason }
                )
              }
            >
              {v.listingStatus === 'SUSPENDED'
                ? 'Gỡ đình chỉ'
                : 'Đình chỉ xe'}
            </button>
          </>
        )}
      </Section>

      <ImagesPanel
        v={v}
        editable={editable}
        reload={reload}
      />

      <DocumentsPanel
        v={v}
        editable={editable}
        reload={reload}
      />

      {view === 'admin' &&
        v.approvalStatus === 'PENDING' &&
        v.listingStatus !== 'SUSPENDED' &&
        v.listingStatus !== 'DELETED' && (
          <ReviewPanel v={v} reload={reload} />
        )}

      {owner && v.listingStatus !== 'DELETED' && (
        <PeriodsPanel
          vehicleId={v.vehicleId}
          editable={v.listingStatus !== 'SUSPENDED'}
        />
      )}

      {owner && (
        <p className="text-sm text-slate-600">
          Doanh thu và hiệu suất xe thuộc Report & Statistics.
        </p>
      )}
    </>
  )
}

function ImagesPanel({
  v,
  editable,
  reload
}: {
  v: OwnerVehicleDto
  editable: boolean
  reload: () => void
}) {
  const [file, setFile] = useState<File | null>(null)
  const [primary, setPrimary] = useState(false)

  const action = useAction(reload)
  const base = `/owner/vehicles/${v.vehicleId}/images`

  function upload(e: FormEvent) {
    e.preventDefault()

    if (!file) return

    const form = new FormData()
    form.set('file', file)
    form.set('isPrimary', String(primary))

    void action.run(() =>
      vehicleRequest(base, {
        method: 'POST',
        body: form
      })
    )
  }

  return (
    <Section title={`Ảnh xe (${v.images.length}/10)`}>
      <p>
        3–10 ảnh, JPEG/PNG/WebP, tối đa 5 MiB mỗi ảnh.
      </p>

      <ErrorNotice error={action.error} />

      <div className="grid gap-3 sm:grid-cols-3">
        {v.images.map(img => (
          <div
            key={img.imageId}
            className="space-y-2 rounded border p-3"
          >
            <button
              type="button"
              className={secondary}
              disabled={action.busy}
              onClick={() =>
                void action.run(
                  () =>
                    downloadPrivateVehicleFile(
                      img.url,
                      `vehicle-image-${img.imageId}`
                    ),
                  false
                )
              }
            >
              Tải ảnh #{img.sortOrder + 1}
            </button>

            <p>
              {img.isPrimary ? 'Ảnh chính' : 'Ảnh phụ'}
            </p>

            {editable && (
              <>
                <button
                  className={secondary}
                  disabled={action.busy || img.isPrimary}
                  onClick={() =>
                    void action.run(() =>
                      vehicleRequest(
                        `${base}/${img.imageId}`,
                        jsonBody('PATCH', {
                          isPrimary: true,
                          sortOrder: img.sortOrder,
                          version: img.version
                        })
                      )
                    )
                  }
                >
                  Đặt ảnh chính
                </button>

                <button
                  className={secondary}
                  disabled={action.busy}
                  onClick={() => {
                    if (window.confirm('Xóa ảnh?')) {
                      void action.run(() =>
                        vehicleRequest(
                          `${base}/${img.imageId}`,
                          jsonBody('DELETE')
                        )
                      )
                    }
                  }}
                >
                  Xóa
                </button>
              </>
            )}
          </div>
        ))}
      </div>

      {editable && (
        <form className="space-y-2" onSubmit={upload}>
          <input
            className={field}
            type="file"
            accept="image/png,image/jpeg,image/webp"
            required
            onChange={e =>
              setFile(e.target.files?.[0] ?? null)
            }
          />

          <label className="flex gap-2">
            <input
              type="checkbox"
              checked={primary}
              onChange={e => setPrimary(e.target.checked)}
            />
            Chọn làm ảnh chính
          </label>

          <button
            className={button}
            disabled={action.busy || !file}
          >
            Tải ảnh lên
          </button>
        </form>
      )}
    </Section>
  )
}

function DocumentsPanel({
  v,
  editable,
  reload
}: {
  v: OwnerVehicleDto
  editable: boolean
  reload: () => void
}) {
  const [file, setFile] = useState<File | null>(null)
  const [type, setType] = useState('REGISTRATION')
  const [expiry, setExpiry] = useState('')

  const action = useAction(reload)
  const base = `/owner/vehicles/${v.vehicleId}/documents`

  return (
    <Section title="Giấy tờ phương tiện">
      <p>
        Hồ sơ riêng tư, chỉ Owner và Admin được truy cập.
        Mỗi lần thay thế tạo phiên bản mới.
      </p>

      <ErrorNotice error={action.error} />

      {v.documents.map(d => (
        <div
          className="rounded border p-3"
          key={d.documentId}
        >
          <p>
            {d.documentType} · v{d.documentVersion} ·{' '}
            {d.documentStatus}
          </p>

          <p>Hạn: {d.expiresOn ?? 'Không có'}</p>

          {d.rejectionReason && (
            <p>{d.rejectionReason}</p>
          )}

          <button
            type="button"
            className={secondary}
            disabled={action.busy}
            onClick={() =>
              void action.run(
                () =>
                  downloadPrivateVehicleFile(
                    `/api/v1${base}/${d.documentId}/file`,
                    `${d.documentType}-${d.documentVersion}`
                  ),
                false
              )
            }
          >
            Tải hồ sơ (cần xác thực)
          </button>
        </div>
      ))}

      {editable && (
        <form
          className="space-y-3"
          onSubmit={e => {
            e.preventDefault()

            if (!file) return

            const form = new FormData()

            form.set('file', file)
            form.set('documentType', type)

            if (expiry) {
              form.set('expiresOn', expiry)
            }

            void action.run(() =>
              vehicleRequest(base, {
                method: 'POST',
                body: form
              })
            )
          }}
        >
          <SelectField
            label="Loại giấy tờ"
            value={type}
            values={VehicleDocumentTypeValues}
            change={setType}
          />

          <label>
            Hết hạn
            <input
              className={field}
              type="date"
              required={type !== 'REGISTRATION'}
              value={expiry}
              onChange={e => setExpiry(e.target.value)}
            />
          </label>

          <input
            className={field}
            type="file"
            accept="application/pdf,image/jpeg,image/png,image/webp"
            required
            onChange={e =>
              setFile(e.target.files?.[0] ?? null)
            }
          />

          <button
            className={button}
            disabled={action.busy || !file}
          >
            Tải lên / thay thế
          </button>
        </form>
      )}
    </Section>
  )
}

function ReviewPanel({
  v,
  reload
}: {
  v: OwnerVehicleDto
  reload: () => void
}) {
  const [decisions, setDecisions] =
    useState<Record<string, string>>({})

  const [reasons, setReasons] =
    useState<Record<string, string>>({})

  const [reason, setReason] = useState('')
  const [exemption, setExemption] = useState('')

  const action = useAction(reload)

  const current = Array.from(
    v.documents.reduce(
      (map, d) => {
        const old = map.get(d.documentType)

        if (!old || old.documentVersion < d.documentVersion) {
          map.set(d.documentType, d)
        }

        return map
      },
      new Map<string, VehicleDocumentDto>()
    ).values()
  )

  function review(decision: 'APPROVE' | 'REJECT') {
    if (!window.confirm('Xác nhận kết quả duyệt hồ sơ?')) {
      return
    }

    const documentDecisions = current
      .filter(d => decisions[d.documentId])
      .map(d => ({
        documentId: d.documentId,
        version: d.version,
        decision: decisions[d.documentId],
        reason: reasons[d.documentId] || null
      }))

    void action.run(() =>
      vehicleApi.action(
        'admin',
        v.vehicleId,
        'review',
        {
          decision,
          reason: reason || null,
          documentDecisions,
          inspectionExemptionReason: exemption || null,
          existingVehicleIdentityId: null,
          version: v.version
        }
      )
    )
  }

  return (
    <Section title="Duyệt xe và giấy tờ">
      <ErrorNotice error={action.error} />

      {current.map(d => (
        <div
          key={d.documentId}
          className="rounded border p-3 space-y-2"
        >
          <p>
            {d.documentType} · {d.documentStatus}
          </p>

          <SelectField
            label="Quyết định"
            value={decisions[d.documentId] ?? ''}
            values={['APPROVE', 'REJECT']}
            change={value =>
              setDecisions(old => ({
                ...old,
                [d.documentId]: value
              }))
            }
            all
          />

          {decisions[d.documentId] === 'REJECT' && (
            <label>
              Lý do từ chối giấy tờ

              <input
                className={field}
                maxLength={1000}
                value={reasons[d.documentId] ?? ''}
                onChange={e =>
                  setReasons(old => ({
                    ...old,
                    [d.documentId]: e.target.value
                  }))
                }
              />
            </label>
          )}
        </div>
      ))}

      {!v.information.inspectionRequired && (
        <label>
          Lý do miễn đăng kiểm

          <textarea
            className={field}
            maxLength={1000}
            value={exemption}
            onChange={e => setExemption(e.target.value)}
          />
        </label>
      )}

      <label>
        Lý do từ chối listing

        <textarea
          className={field}
          maxLength={1000}
          value={reason}
          onChange={e => setReason(e.target.value)}
        />
      </label>

      <div className="flex gap-2">
        <button
          className={button}
          disabled={
            action.busy ||
            (!v.information.inspectionRequired &&
              !exemption.trim()) ||
            current.some(
              d =>
                decisions[d.documentId] === 'REJECT' ||
                (
                  d.documentStatus !== 'APPROVED' &&
                  decisions[d.documentId] !== 'APPROVE'
                )
            )
          }
          onClick={() => review('APPROVE')}
        >
          Duyệt
        </button>

        <button
          className={secondary}
          disabled={
            action.busy ||
            !reason.trim() ||
            current.some(
              d =>
                decisions[d.documentId] === 'REJECT' &&
                !reasons[d.documentId]?.trim()
            )
          }
          onClick={() => review('REJECT')}
        >
          Từ chối
        </button>
      </div>
    </Section>
  )
}

function localValue(value: string) {
  return new Date(
    Date.parse(value) + 7 * 3600000
  ).toISOString().slice(0, 16)
}

function PeriodsPanel({
  vehicleId,
  editable
}: {
  vehicleId: string
  editable: boolean
}) {
  const [revision, setRevision] = useState(0)
  const [start, setStart] = useState('')
  const [end, setEnd] = useState('')
  const [reason, setReason] = useState('')

  const [edit, setEdit] =
    useState<UnavailablePeriodDto | null>(null)

  const load = useCallback(
    (signal: AbortSignal) =>
      vehicleApi.periods(vehicleId, signal),
    [vehicleId]
  )

  const state = useLoad(load, revision)

  const base =
    `/owner/vehicles/${vehicleId}/unavailable-periods`

  const action = useAction(() => {
    setRevision(n => n + 1)
    setEdit(null)
    setStart('')
    setEnd('')
    setReason('')
  })

  return (
    <Section title="Khoảng thời gian không cho thuê">
      <ErrorNotice
        error={state.error || action.error}
      />

      {state.data?.map(p => (
        <div
          className="space-y-2 rounded border p-3"
          key={p.periodId}
        >
          <p>
            {formatDateTime(p.startAt)} –{' '}
            {formatDateTime(p.endAt)}
          </p>

          <p>{p.reason}</p>

          {editable && (
            <div className="flex gap-2">
              <button
                className={secondary}
                onClick={() => {
                  setEdit(p)
                  setStart(localValue(p.startAt))
                  setEnd(localValue(p.endAt))
                  setReason(p.reason ?? '')
                }}
              >
                Sửa
              </button>

              <button
                className={secondary}
                disabled={action.busy}
                onClick={() => {
                  if (
                    window.confirm(
                      'Bỏ khoảng thời gian này?'
                    )
                  ) {
                    void action.run(() =>
                      vehicleRequest(
                        `${base}/${p.periodId}`,
                        jsonBody('DELETE')
                      )
                    )
                  }
                }}
              >
                Bỏ chặn
              </button>
            </div>
          )}
        </div>
      ))}

      {editable && (
        <form
          className="space-y-2"
          onSubmit={e => {
            e.preventDefault()

            void action.run(() =>
              vehicleRequest(
                edit
                  ? `${base}/${edit.periodId}`
                  : base,
                jsonBody(edit ? 'PATCH' : 'POST', {
                  startAt: toVietnamUtc(start),
                  endAt: toVietnamUtc(end),
                  reason,
                  version: edit?.version ?? null
                })
              )
            )
          }}
        >
          <div className="grid gap-2 sm:grid-cols-2">
            <label>
              Từ (GMT+7)

              <input
                type="datetime-local"
                className={field}
                required
                value={start}
                onChange={e => setStart(e.target.value)}
              />
            </label>

            <label>
              Đến (GMT+7)

              <input
                type="datetime-local"
                className={field}
                required
                value={end}
                onChange={e => setEnd(e.target.value)}
              />
            </label>
          </div>

          <label>
            Lý do

            <input
              className={field}
              required
              maxLength={500}
              value={reason}
              onChange={e => setReason(e.target.value)}
            />
          </label>

          <button
            className={button}
            disabled={action.busy}
          >
            {edit
              ? 'Cập nhật khoảng chặn'
              : 'Thêm khoảng chặn'}
          </button>

          {edit && (
            <button
              type="button"
              className={secondary}
              onClick={() => {
                setEdit(null)
                setStart('')
                setEnd('')
                setReason('')
              }}
            >
              Hủy sửa
            </button>
          )}
        </form>
      )}
    </Section>
  )
}