import { CarFront, SlidersHorizontal, RotateCcw, MapPin, Images, FileCheck, ArrowRight } from 'lucide-react'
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
import { useConfirmDialog } from '../../../shared/components/useConfirmDialog'
import { getProvinceName, provinces } from '../../../shared/utils/provinces'
import { vehicleLabel, submissionIssueLabel } from '../vehicleManagementLabels'
import { SearchChoice, SearchDateOnly, SearchDateTime } from '../components/VehicleSearchControls'
import { vietnamNow, calendarValue, shiftMinutes } from '../vehicleSearchCalendar'
import './vehicleSearch.css'
import './vehicleManagement.css'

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

const approvalDecisionOptions = [
  { value: '', label: 'Chọn quyết định' },
  { value: 'APPROVE', label: 'Duyệt' },
  { value: 'REJECT', label: 'Từ chối' }
] as const

function todayIsoDate() {
  return vietnamNow().slice(0, 10)
}

function formatDateOnly(value?: string | null) {
  if (!value) return 'Không có'
  return /^\d{4}-\d{2}-\d{2}$/.test(value) ? value.split('-').reverse().join('/') : value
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
            {vehicleLabel(x)}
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
    <main className="mx-auto max-w-6xl space-y-4 p-5 mr-vm-page mr-vm-list">
      <div className="mr-vm-heading flex flex-wrap items-center justify-between gap-3">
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
        className={`${panel} mr-vm-list-filter`}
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
        <div className="mr-vm-filter-fields">
          <label>
            Từ khóa
            <input placeholder="Tên xe, biển số…"
              className={field}
              value={q}
              onChange={e => setQ(e.target.value)}
            />
          </label>

          <SearchChoice variant="field" label="Duyệt hồ sơ" value={approval} choices={[{value:"",label:"Tất cả"}, ...ApprovalStatusValues.map(value=>({value,label:vehicleLabel(value)}))]} onChange={setApproval}/>

          <SearchChoice variant="field" label="Hiển thị" value={listing} choices={[{value:"",label:"Tất cả"}, ...ListingStatusValues.map(value=>({value,label:vehicleLabel(value)}))]} onChange={setListing}/>

          {view === 'admin' && (
            <label>
              Mã chủ xe
              <input
                className={field}
                value={ownerId}
                onChange={e => setOwnerId(e.target.value)}
              />
            </label>
          )}
          <div className="mr-vm-filter-actions"><button className={button}><SlidersHorizontal size={15}/> Lọc</button><button type="button" className={secondary} onClick={()=>{setQ('');setApproval('');setListing('');setOwnerId('');setQuery('');setPage(1)}}><RotateCcw size={15}/> Đặt lại</button></div>
        </div>
      </form>

      <ErrorNotice error={state.error} />

      {state.loading && <p>Đang tải…</p>}

      {state.data && (
        <>
          <p className="mr-vm-count">{state.data.totalItems} phương tiện</p>
          <div className="mr-vm-results grid gap-4 md:grid-cols-2">
            {state.data.items.map(v => (
              <article className={`${panel} mr-vm-vehicle`} key={v.vehicleId}>
                <div className="mr-vm-card-head">
                  <div className="mr-vm-car-icon"><CarFront size={25}/></div>
                  <div className="mr-vm-car-name"><h2>{v.information.brand} {v.information.model}</h2><p>{v.information.licensePlate}</p></div>
                  <div className="mr-vm-badges"><span data-status={v.approvalStatus}>{vehicleLabel(v.approvalStatus)}</span><span data-status={v.listingStatus}>{vehicleLabel(v.listingStatus)}</span></div>
                </div>
                <p className="mr-vm-meta"><MapPin size={15}/>{v.information.districtName} · {getProvinceName(v.information.provinceCode)}</p>
                <div className="mr-vm-price"><div><span>Giá theo ngày</span><strong>{formatMoney(v.information.dailyRate)}</strong></div><div><span>Giá theo giờ</span><strong>{formatMoney(v.information.hourlyRate)}</strong></div></div>
                <div className="mr-vm-card-foot"><div className="mr-vm-meta"><Images size={15}/>{v.images.length} ảnh <FileCheck size={15}/>{v.documents.length} hồ sơ</div><Link className={secondary} to={`/${view}/vehicles/${v.vehicleId}`}>Chi tiết <ArrowRight size={14}/></Link></div>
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
    <main className="mx-auto max-w-4xl space-y-4 p-5 mr-vm-page mr-vm-form">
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
    ['provinceCode', 'Tỉnh / Thành phố', 20],
    ['districtName', 'Quận / Huyện (cũ)', 100],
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
              list={k === 'provinceCode' ? 'vehicle-province-codes' : undefined}
              placeholder={k === 'provinceCode' ? 'Chọn hoặc nhập mã tỉnh/thành phố' : k === 'districtName' ? 'Ví dụ: Quận 7' : undefined}
              onChange={e => change(k, e.target.value)}
            />
            {k === 'provinceCode' && <><datalist id="vehicle-province-codes">{provinces.map(p => <option key={p.code} value={p.code}>{p.name}</option>)}</datalist><small className="text-slate-500">{data.provinceCode && getProvinceName(data.provinceCode) !== data.provinceCode ? getProvinceName(data.provinceCode) : 'Sử dụng mã tỉnh/thành phố trong danh mục hệ thống.'}</small></>}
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

      <div className="space-y-1 rounded-lg border border-slate-200 bg-slate-50 p-3">
        <label className="flex items-center gap-2 font-medium">
          <input
            type="checkbox"
            checked={!data.inspectionRequired}
            onChange={e => change('inspectionRequired', !e.target.checked)}
          />
          Xin miễn nộp giấy đăng kiểm
        </label>
        <p className="text-sm text-slate-600">Chỉ chọn nếu xe thuộc diện được miễn theo quy định. Quản trị viên phải kiểm tra và ghi lý do miễn khi duyệt. Nếu không được miễn, hãy tải lên giấy đăng kiểm còn hiệu lực.</p>
      </div>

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
    <main className="mx-auto max-w-5xl space-y-4 p-5 mr-vm-page mr-vm-detail">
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
  const { confirm, dialog } = useConfirmDialog()
  const submissionIssues = v.submissionIssues

  const owner = view === 'owner'

  const editable =
    owner &&
    v.listingStatus !== 'DELETED' &&
    v.listingStatus !== 'SUSPENDED' &&
    v.approvalStatus !== 'PENDING'

  async function transition(name: string, body?: unknown) {
    if (name === 'submit-review') {
      if (!submissionIssues || submissionIssues.length) return
      if (!await confirm('Quản trị viên sẽ kiểm tra thông tin và giấy tờ. Xe chưa thể nhận yêu cầu thuê trong thời gian chờ duyệt.', {
        title: 'Gửi xe để chờ duyệt', confirmLabel: 'Xác nhận gửi duyệt',
        details: [
          `Xe: ${v.information.brand} ${v.information.model} · ${v.information.licensePlate}`,
          `Giá: ${formatMoney(v.information.hourlyRate)}/giờ · ${formatMoney(v.information.dailyRate)}/ngày`,
          `Hồ sơ: ${v.images.length} ảnh, đủ giấy tờ bắt buộc để gửi duyệt`,
          v.information.inspectionRequired ? 'Giấy đăng kiểm: bắt buộc' : 'Có đề nghị miễn đăng kiểm, chờ quản trị viên xác nhận',
          publish ? 'Tự động công khai sau khi được duyệt' : 'Tiếp tục ẩn xe sau khi được duyệt',
        ],
      })) return
    } else {
      const messages: Record<string, string> = { hide: 'Ẩn xe khỏi danh sách tìm kiếm?', restore: 'Hiển thị lại xe?', delete: 'Xóa xe khỏi danh sách quản lý?', reinstate: 'Gỡ đình chỉ xe?', suspend: 'Đình chỉ xe?' }
      if (!await confirm(messages[name] ?? 'Bạn có muốn tiếp tục?')) return
    }
    void action.run(() => vehicleApi.action(view, v.vehicleId, name, body))
  }

  return (
    <>
      {dialog}
      <Section title={`${v.information.brand} ${v.information.model}`}>
        <p>
          {vehicleLabel(v.approvalStatus)} · {vehicleLabel(v.listingStatus)}
        </p>

        <p>
          {v.information.licensePlate} · {v.information.pickupAddress}
        </p>

        <p>
          {v.information.manufactureYear} ·{' '}
          {v.information.seatingCapacity} chỗ ·{' '}
          {vehicleLabel(v.information.transmissionType)} ·{' '}
          {vehicleLabel(v.information.fuelType)}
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

        {editable && ['DRAFT', 'REJECTED'].includes(v.approvalStatus) && (
          <div className="space-y-2 rounded-xl border border-slate-200 bg-slate-50 p-4">
            <h3 className="font-semibold">Điều kiện gửi duyệt</h3>
            {!submissionIssues ? <p className="text-sm text-amber-800">Chưa tải được checklist hồ sơ. Vui lòng khởi động lại Backend phiên bản mới và tải lại trang.</p> : submissionIssues.length === 0 ? (
              <p className="text-sm font-medium text-green-700">✓ Hồ sơ đủ điều kiện gửi duyệt.</p>
            ) : (
              <><p className="text-sm text-amber-800">Vui lòng bổ sung các mục sau trước khi gửi duyệt:</p>
                <ul className="list-disc space-y-1 pl-5 text-sm text-slate-700">
                  {submissionIssues.map(issue => <li key={issue}><a className="text-blue-700 underline underline-offset-2" href={issue === 'IMAGE_COUNT' || issue === 'PRIMARY_IMAGE' ? '#vehicle-images' : '#vehicle-documents'}>{submissionIssueLabel(issue, v.images.length)}</a></li>)}
                </ul></>
            )}
          </div>
        )}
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
                  disabled={action.busy || !submissionIssues || submissionIssues.length > 0}
                  onClick={() =>
                    void transition('submit-review', {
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

      <div id="vehicle-images" className="scroll-mt-24">
        <ImagesPanel v={v} editable={editable} reload={reload} />
      </div>
      <div id="vehicle-documents" className="scroll-mt-24">
        <DocumentsPanel v={v} editable={editable} reload={reload} />
      </div>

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
  const expiryValid = expiry ? expiry >= todayIsoDate() && calendarValue(expiry, '00', '00') !== null : type === 'REGISTRATION'

  const action = useAction(reload)
  const base = `/owner/vehicles/${v.vehicleId}/documents`

  return (
    <Section title="Giấy tờ phương tiện">
      <p>
        Hồ sơ riêng tư, chỉ chủ xe và quản trị viên được truy cập.
        Mỗi lần thay thế tạo phiên bản mới.
      </p>

      <ErrorNotice error={action.error} />

      {v.documents.map(d => (
        <div
          className="rounded border p-3"
          key={d.documentId}
        >
          <p>
            {vehicleLabel(d.documentType)} · v{d.documentVersion} · {vehicleLabel(d.documentStatus)}
          </p>

          <p>Hạn: {formatDateOnly(d.expiresOn)}</p>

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

            if (!file || !expiryValid) return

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
            change={value => { setType(value); setExpiry('') }}
          />

          <div className="space-y-2">
            <SearchDateOnly label="Ngày hết hạn" value={expiry} onChange={setExpiry} min={todayIsoDate()} disabled={action.busy} />
            <p className="text-sm text-slate-500">
              {type === 'REGISTRATION' ? 'Có thể để trống nếu giấy đăng ký xe không có hạn.' : 'Bắt buộc chọn ngày hết hạn của giấy tờ.'}
            </p>
            {expiry && !expiryValid && <p className="text-sm text-red-700" role="alert">Ngày hết hạn không hợp lệ hoặc đã qua.</p>}
          </div>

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
            disabled={action.busy || !file || !expiryValid}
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
  const [decisions, setDecisions] = useState<Record<string, string>>({})
  const [reasons, setReasons] = useState<Record<string, string>>({})
  const [listingDecision, setListingDecision] = useState('')
  const [reason, setReason] = useState('')
  const [exemption, setExemption] = useState('')
  const { confirm, dialog } = useConfirmDialog()

  const action = useAction(reload)

  const current = Array.from(
    v.documents.reduce((map, d) => {
      const old = map.get(d.documentType)
      if (!old || old.documentVersion < d.documentVersion) {
        map.set(d.documentType, d)
      }
      return map
    }, new Map<string, VehicleDocumentDto>()).values()
  )

  const canApprove =
    listingDecision === 'APPROVE' &&
    current.every(
      d =>
        decisions[d.documentId] !== 'REJECT' &&
        (d.documentStatus === 'APPROVED' || decisions[d.documentId] === 'APPROVE')
    ) &&
    (v.information.inspectionRequired || Boolean(exemption.trim()))

  const canReject =
    listingDecision === 'REJECT' &&
    reason.trim().length > 0 &&
    current.every(
      d =>
        decisions[d.documentId] !== 'REJECT' ||
        !!reasons[d.documentId]?.trim()
    )

  async function submitReview() {
    if (action.busy || (!canApprove && !canReject)) return

    const documentDecisions = current
      .filter(d => decisions[d.documentId])
      .map(d => ({
        documentId: d.documentId,
        version: d.version,
        decision: decisions[d.documentId],
        reason: reasons[d.documentId] || null
      }))

    const approved = listingDecision === 'APPROVE'
    if (!await confirm(approved ? 'Xác nhận phê duyệt hồ sơ và các giấy tờ đã chọn?' : 'Xác nhận từ chối hồ sơ xe?', {
      title: approved ? 'Xác nhận duyệt xe' : 'Xác nhận từ chối xe',
      confirmLabel: approved ? 'Duyệt ngay' : 'Xác nhận từ chối',
      details: [
        `Xe: ${v.information.brand} ${v.information.model} · ${v.information.licensePlate}`,
        ...current.map(d => `${vehicleLabel(d.documentType)}: ${decisions[d.documentId] ? vehicleLabel(decisions[d.documentId]) : 'Giữ nguyên'}${decisions[d.documentId] === 'REJECT' ? ` — ${reasons[d.documentId]}` : ''}`),
        ...(!approved ? [`Lý do: ${reason}`] : []),
        ...(approved && !v.information.inspectionRequired ? [`Lý do miễn đăng kiểm: ${exemption}`] : []),
      ],
    })) return

    void action.run(() =>
      vehicleApi.action('admin', v.vehicleId, 'review', {
        decision: listingDecision,
        reason: reason || null,
        documentDecisions,
        inspectionExemptionReason: exemption || null,
        existingVehicleIdentityId: null,
        version: v.version
      })
    )
  }

  return (
    <Section title="Duyệt xe và giấy tờ">
      {dialog}
      <ErrorNotice error={action.error} />

      <div className="space-y-4">
        {current.map(d => (
          <div
            key={d.documentId}
            className="space-y-3 rounded-2xl border border-slate-200 bg-white p-4"
          >
            <div className="space-y-1">
              <p className="font-semibold text-slate-900">
                {vehicleLabel(d.documentType)}
              </p>
              <p className="text-sm text-slate-500">
                Trạng thái hiện tại: {vehicleLabel(d.documentStatus)}
              </p>
              <p className="text-sm text-slate-500">
                Hết hạn: {formatDateOnly(d.expiresOn)}
              </p>
            </div>

            <label className="block">
              <span className="mb-1 block font-medium">Lựa chọn</span>
              <select
                className={field}
                value={decisions[d.documentId] ?? ''}
                onChange={e =>
                  setDecisions(old => ({
                    ...old,
                    [d.documentId]: e.target.value
                  }))
                }
              >
                {approvalDecisionOptions.map(x => (
                  <option key={x.value} value={x.value}>
                    {x.label}
                  </option>
                ))}
              </select>
            </label>

            {decisions[d.documentId] === 'REJECT' && (
              <label className="block">
                <span className="mb-1 block font-medium">
                  Lý do từ chối giấy tờ
                </span>
                <textarea
                  className={field}
                  maxLength={1000}
                  rows={3}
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
          <label className="block">
            <span className="mb-1 block font-medium">Lý do miễn đăng kiểm</span>
            <textarea
              className={field}
              rows={3}
              maxLength={1000}
              value={exemption}
              onChange={e => setExemption(e.target.value)}
            />
          </label>
        )}

        <label className="block">
          <span className="mb-1 block font-medium">Quyết định hồ sơ xe</span>
          <select
            className={field}
            value={listingDecision}
            onChange={e => setListingDecision(e.target.value)}
          >
            <option value="">Chọn quyết định</option>
            <option value="APPROVE">Duyệt xe</option>
            <option value="REJECT">Từ chối xe</option>
          </select>
        </label>

        {listingDecision === 'REJECT' && (
          <label className="block">
            <span className="mb-1 block font-medium">Lý do từ chối hồ sơ xe</span>
            <textarea
              className={field}
              rows={4}
              maxLength={1000}
              value={reason}
              onChange={e => setReason(e.target.value)}
            />
          </label>
        )}

        <div className="flex justify-end">
          <button
            type="button"
            className={button}
            disabled={
              action.busy ||
              !listingDecision ||
              (listingDecision === 'APPROVE' && !canApprove) ||
              (listingDecision === 'REJECT' && !canReject)
            }
            onClick={() => void submitReview()}
          >
            Xác nhận kết quả
          </button>
        </div>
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

            if (!start || !end || end <= start || start <= vietnamNow() || end > shiftMinutes(start, 366 * 1440)) return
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
            <SearchDateTime label="Bắt đầu khoảng chặn" mode="future" value={start} onChange={setStart} disabled={action.busy}/>
            <SearchDateTime label="Kết thúc khoảng chặn" mode="future" value={end} onChange={setEnd} min={start ? shiftMinutes(start, 1) : ''} max={start ? shiftMinutes(start, 366 * 1440) : ''} disabled={action.busy}/>
          </div>
          {start && start <= vietnamNow() && <p role="alert" className="text-sm text-red-700">Thời điểm bắt đầu khoảng chặn phải ở tương lai.</p>}
          {start && end && end <= start && <p role="alert" className="text-sm text-red-700">Thời điểm kết thúc phải sau thời điểm bắt đầu.</p>}
          {start && end && end > shiftMinutes(start, 366 * 1440) && <p role="alert" className="text-sm text-red-700">Khoảng chặn tối đa 366 ngày.</p>}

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
            disabled={action.busy || !start || !end || start <= vietnamNow() || end <= start || end > shiftMinutes(start, 366 * 1440)}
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