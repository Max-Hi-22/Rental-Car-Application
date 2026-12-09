import { provinces, getProvinceName } from '../../../shared/utils/provinces'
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
  const [q, setQ] = useState('')
  const [province, setProvince] = useState('')
  const [district, setDistrict] = useState('')
  const [brand, setBrand] = useState('')
  const [seats, setSeats] = useState('')
  const [type, setType] = useState('')
  const [transmission, setTransmission] = useState('')

  const [minPrice, setMinPrice] = useState('')
  const [maxPrice, setMaxPrice] = useState('')
  const [minDaily, setMinDaily] = useState('')
  const [maxDaily, setMaxDaily] = useState('')
  const [rating, setRating] = useState('')

  const [start, setStart] = useState('')
  const [end, setEnd] = useState('')
  const [sort, setSort] = useState('createdAt')

  const [filter, setFilter] =
    useState<Record<string, string | number | undefined>>({})

  const [page, setPage] = useState(1)
  const [error, setError] = useState('')

  const query = queryString({
    ...filter,
    page,
    pageSize: 12,
  })

  const load = useCallback(
    (signal: AbortSignal) => vehicleApi.search(query, signal),
    [query],
  )

  const state = useLoad(load)

  function searchVehicles() {
    try {
      if (Boolean(start) !== Boolean(end)) {
        throw new Error('Cần nhập cả hai thời điểm.')
      }

      setFilter({
        q,
        provinceCode: province,
        districtName: district,
        brand,
        seats,
        vehicleType: type,
        transmissionType: transmission,
        minHourlyRate: minPrice,
        maxHourlyRate: maxPrice,
        minDailyRate: minDaily,
        maxDailyRate: maxDaily,
        minRating: rating,
        scheduledStartAt: start
          ? toVietnamUtc(start)
          : undefined,
        scheduledEndAt: end
          ? toVietnamUtc(end)
          : undefined,
        sortBy: sort,
      })

      setPage(1)
      setError('')
    } catch (err) {
      setError(errorText(err))
    }
  }

  return (
    <main className="mx-auto max-w-6xl space-y-5 px-4 py-5">

      {/* Page heading */}
      <header className="rounded-2xl bg-slate-900 px-6 py-6 text-white">
        <p className="text-xs font-semibold tracking-widest text-blue-200">
          CAR RENTAL / KHÁM PHÁ
        </p>

        <h1 className="mt-2 text-2xl font-bold sm:text-3xl">
          Tìm xe cho hành trình của bạn
        </h1>

        <p className="mt-2 text-sm text-slate-300">
          Lựa chọn xe phù hợp với nhu cầu và lịch trình của bạn.
        </p>
      </header>

      {/* Search form */}
      <form
        className={panel}
        onSubmit={e => {
          e.preventDefault()
          searchVehicles()
        }}
      >
        {/* Basic filters */}
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">

          <label className="space-y-1 text-sm font-medium">
            <span>Từ khóa</span>
            <input
              className={field}
              value={q}
              onChange={e => setQ(e.target.value)}
              placeholder="Toyota, Mazda, Ford..."
            />
          </label>

          <label className="space-y-1 text-sm font-medium">
            <span>Tỉnh/thành phố</span>
            <select
              className={field}
              value={province}
              onChange={e => setProvince(e.target.value)}
            >
              <option value="">Tất cả tỉnh/thành phố</option>

              {provinces.map(p => (
                <option key={p.code} value={p.code}>
                  {p.name}
                </option>
              ))}
            </select>
          </label>

          <label className="space-y-1 text-sm font-medium">
            <span>Loại xe</span>
            <select
              className={field}
              value={type}
              onChange={e => setType(e.target.value)}
            >
              <option value="">Tất cả loại xe</option>

              {VehicleTypeValues.map(x => (
                <option key={x} value={x}>
                  {x}
                </option>
              ))}
            </select>
          </label>

          <label className="space-y-1 text-sm font-medium">
            <span>Nhận xe (GMT+7)</span>
            <input
              className={field}
              type="datetime-local"
              value={start}
              onChange={e => setStart(e.target.value)}
            />
          </label>

          <label className="space-y-1 text-sm font-medium">
            <span>Trả xe (GMT+7)</span>
            <input
              className={field}
              type="datetime-local"
              value={end}
              onChange={e => setEnd(e.target.value)}
            />
          </label>

          <div className="flex items-end">
            <button
              type="submit"
              className={`${button} w-full`}
            >
              Tìm xe
            </button>
          </div>
        </div>

        {/* Advanced filters */}
        <details
          className="border-t border-slate-200 pt-3"
          onInvalidCapture={e => {
            e.currentTarget.open = true
          }}
        >
          <summary className="cursor-pointer select-none text-sm font-semibold text-slate-700 hover:text-blue-700">
            Bộ lọc nâng cao
          </summary>

          <div className="mt-4 grid gap-4 rounded-xl bg-slate-50 p-4 sm:grid-cols-2 lg:grid-cols-3">

            <label className="space-y-1 text-sm font-medium">
              <span>Quận/huyện</span>
              <input
                className={field}
                value={district}
                onChange={e => setDistrict(e.target.value)}
                placeholder="Nhập quận/huyện"
              />
            </label>

            <label className="space-y-1 text-sm font-medium">
              <span>Hãng xe</span>
              <input
                className={field}
                value={brand}
                onChange={e => setBrand(e.target.value)}
                placeholder="Toyota, Honda..."
              />
            </label>

            <label className="space-y-1 text-sm font-medium">
              <span>Số ghế</span>
              <input
                className={field}
                type="number"
                min="2"
                max="9"
                value={seats}
                onChange={e => setSeats(e.target.value)}
                placeholder="Tất cả"
              />
            </label>

            <label className="space-y-1 text-sm font-medium">
              <span>Hộp số</span>
              <select
                className={field}
                value={transmission}
                onChange={e => setTransmission(e.target.value)}
              >
                <option value="">Tất cả</option>

                {TransmissionTypeValues.map(x => (
                  <option key={x} value={x}>
                    {x}
                  </option>
                ))}
              </select>
            </label>

            <label className="space-y-1 text-sm font-medium">
              <span>Đánh giá tối thiểu</span>
              <input
                className={field}
                type="number"
                min="0"
                max="5"
                step="0.1"
                value={rating}
                onChange={e => setRating(e.target.value)}
                placeholder="0 - 5"
              />
            </label>

            <label className="space-y-1 text-sm font-medium">
              <span>Giá giờ từ (VNĐ)</span>
              <input
                className={field}
                type="number"
                min="0"
                value={minPrice}
                onChange={e => setMinPrice(e.target.value)}
                placeholder="Không giới hạn"
              />
            </label>

            <label className="space-y-1 text-sm font-medium">
              <span>Giá giờ đến (VNĐ)</span>
              <input
                className={field}
                type="number"
                min="0"
                value={maxPrice}
                onChange={e => setMaxPrice(e.target.value)}
                placeholder="Không giới hạn"
              />
            </label>

            <label className="space-y-1 text-sm font-medium">
              <span>Giá ngày từ (VNĐ)</span>
              <input
                className={field}
                type="number"
                min="0"
                value={minDaily}
                onChange={e => setMinDaily(e.target.value)}
                placeholder="Không giới hạn"
              />
            </label>

            <label className="space-y-1 text-sm font-medium">
              <span>Giá ngày đến (VNĐ)</span>
              <input
                className={field}
                type="number"
                min="0"
                value={maxDaily}
                onChange={e => setMaxDaily(e.target.value)}
                placeholder="Không giới hạn"
              />
            </label>

            <div className="flex justify-end sm:col-span-2 lg:col-span-3">
              <button
                type="submit"
                className={button}
              >
                Áp dụng bộ lọc
              </button>
            </div>
          </div>
        </details>

        {/* Sorting */}
        <div className="flex flex-wrap items-center justify-between gap-3 border-t border-slate-200 pt-3">
          <span className="text-sm text-slate-500">
            Tìm phương tiện phù hợp với nhu cầu của bạn
          </span>

          <label className="flex items-center gap-2 text-sm">
            <span className="whitespace-nowrap">
              Sắp xếp:
            </span>

            <select
              className={field}
              value={sort}
              onChange={e => {
                const value = e.target.value

                setSort(value)

                setFilter(previous => ({
                  ...previous,
                  sortBy: value,
                }))

                setPage(1)
              }}
            >
              <option value="createdAt">Mới nhất</option>

              <option value="hourlyRate">
                Giá giờ tăng dần
              </option>

              <option value="dailyRate">
                Giá ngày tăng dần
              </option>

              <option value="averageRating">
                Đánh giá cao nhất
              </option>
            </select>
          </label>
        </div>

        <ErrorNotice error={error} />
      </form>

      {/* Loading and error */}
      <ErrorNotice error={state.error} />

      {state.loading && (
        <p
          role="status"
          className="py-6 text-center text-sm text-slate-500"
        >
          Đang tải danh sách xe...
        </p>
      )}

      {/* Search results */}
      {state.data && (
        <>
          <div className="flex items-center justify-between">
            <h2 className="text-xl font-bold text-slate-900">
              Danh sách xe
            </h2>

            <p className="text-sm text-slate-600">
              {state.data.totalItems} xe phù hợp
            </p>
          </div>

          {/* Empty results */}
          {state.data.items.length === 0 && (
            <div className="rounded-xl border border-dashed border-slate-300 bg-white p-10 text-center">
              <h3 className="font-semibold text-slate-800">
                Không tìm thấy xe phù hợp
              </h3>

              <p className="mt-2 text-sm text-slate-500">
                Hãy thử thay đổi từ khóa hoặc điều kiện tìm kiếm.
              </p>
            </div>
          )}

          {/* Vehicle cards */}
          <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
            {state.data.items.map(v => (
              <article
                key={v.vehicleId}
                className="flex flex-col overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm transition-shadow hover:shadow-md"
              >
                {v.primaryImageUrl ? (
                  <img
                    src={v.primaryImageUrl}
                    alt={`${v.brand} ${v.model}`}
                    className="h-48 w-full object-cover"
                    loading="lazy"
                  />
                ) : (
                  <div className="flex h-48 items-center justify-center bg-slate-100 text-sm text-slate-500">
                    Chưa có ảnh
                  </div>
                )}

                <div className="flex flex-1 flex-col gap-3 p-4">

                  {/* Vehicle name */}
                  <div>
                    <h3 className="text-lg font-bold text-slate-900">
                      {v.brand} {v.model}
                    </h3>

                    <p className="mt-1 text-sm text-slate-500">
                      {v.districtName}, {getProvinceName(v.provinceCode)}
                    </p>
                  </div>

                  {/* Vehicle specifications */}
                  <div className="flex flex-wrap gap-2 text-xs text-slate-600">
                    <span className="rounded-md bg-slate-100 px-2 py-1">
                      {v.manufactureYear}
                    </span>

                    <span className="rounded-md bg-slate-100 px-2 py-1">
                      {v.seatingCapacity} chỗ
                    </span>

                    <span className="rounded-md bg-slate-100 px-2 py-1">
                      {v.transmissionType}
                    </span>
                  </div>

                  {/* Rating */}
                  <p className="text-sm text-slate-600">
                    <span className="text-amber-500">★ </span>

                    {v.averageRating ?? 'Chưa có đánh giá'}

                    <span className="ml-1 text-slate-400">
                      ({v.reviewCount})
                    </span>
                  </p>

                  {/* Availability */}
                  {v.availabilityStatus === 'AVAILABLE' && (
                    <p className="rounded-md bg-green-50 px-2 py-1 text-xs font-medium text-green-700">
                      Có thể thuê trong khoảng đã chọn
                    </p>
                  )}

                  {/* Promotions */}
                  {v.eligiblePromotionCount > 0 && (
                    <p className="text-sm font-medium text-orange-600">
                      {v.eligiblePromotionCount} ưu đãi khả dụng
                    </p>
                  )}

                  {/* Prices and detail link */}
                  <div className="mt-auto space-y-3 border-t border-slate-100 pt-3">

                    <div>
                      <p className="text-xl font-bold text-blue-800">
                        {formatMoney(v.dailyRate)}
                        <span className="text-sm font-normal text-slate-500">
                          /ngày
                        </span>
                      </p>

                      <p className="text-sm text-slate-500">
                        {formatMoney(v.hourlyRate)}/giờ
                      </p>
                    </div>

                    <Link
                      className={`${button} block w-full text-center`}
                      to={`/vehicles/${v.vehicleId}`}
                    >
                      Xem chi tiết
                    </Link>
                  </div>
                </div>
              </article>
            ))}
          </div>

          {state.data.totalPages > 1 && (
            <Pagination
              page={page}
              total={state.data.totalPages}
              change={setPage}
            />
          )}
        </>
      )}
    </main>
  )
}


export function VehiclePublicDetailPage(){
  const {vehicleId=''}=useParams(),[reviewPage,setReviewPage]=useState(1),[start,setStart]=useState(''),[end,setEnd]=useState(''),[busy,setBusy]=useState(false),[error,setError]=useState('')
  const [availability,setAvailability]=useState<VehicleAvailabilityDto|null>(null),[promotions,setPromotions]=useState<PromotionSummaryDto[]>([])
  const load=useCallback((signal:AbortSignal)=>vehicleApi.detail(vehicleId,signal),[vehicleId]);const state=useLoad(load)
  const loadReviews=useCallback((signal:AbortSignal)=>vehicleApi.reviews(vehicleId,reviewPage,signal),[vehicleId,reviewPage]);const reviews=useLoad(loadReviews)
  const v=state.data
  return <main className="mx-auto max-w-5xl space-y-5 p-5"><Link className="text-blue-700 underline" to="/vehicles">ΓåÉ T├¼m xe</Link><ErrorNotice error={state.error}/>{state.loading&&<p>─Éang tß║úiΓÇª</p>}{v&&<>
    <section className={panel}><h1 className="text-3xl font-bold">{v.summary.brand} {v.summary.model}</h1><p>{v.summary.districtName}, {getProvinceName(v.summary.provinceCode)}</p><div className="grid gap-3 sm:grid-cols-2">{v.images.map(img=><img key={img.imageId} src={img.url} alt="ß║ónh ph╞░╞íng tiß╗çn" className="h-64 w-full rounded-xl object-cover"/>)}</div><p>{v.summary.manufactureYear} ┬╖ {v.summary.vehicleType} ┬╖ {v.summary.transmissionType} ┬╖ {v.fuelType} ┬╖ {v.summary.seatingCapacity} chß╗ù</p><p className="whitespace-pre-wrap">{v.description}</p><p className="text-xl font-bold">{formatMoney(v.summary.hourlyRate)}/giß╗¥ ┬╖ {formatMoney(v.summary.dailyRate)}/ng├áy</p><p>Gi├í cuß╗æi c├╣ng v├á quy tß║»c t├¡nh ph├¡ do Payment x├íc nhß║¡n tß║íi b╞░ß╗¢c b├ío gi├í.</p></section>
    <section className={panel}><h2 className="text-xl font-bold">Kiß╗âm tra lß╗ïch thu├¬</h2><form className="space-y-3" onSubmit={async e=>{e.preventDefault();setBusy(true);setError('');setAvailability(null);setPromotions([]);try{const s=toVietnamUtc(start),t=toVietnamUtc(end);setAvailability(await vehicleApi.availability(vehicleId,s,t));setPromotions(await vehicleApi.promotions(vehicleId,s,t))}catch(err){setError(errorText(err))}finally{setBusy(false)}}}><div className="grid gap-3 sm:grid-cols-2"><label>Nhß║¡n xe (GMT+7)<input required className={field} type="datetime-local" disabled={busy} value={start} onChange={e=>{setStart(e.target.value);setAvailability(null);setPromotions([])}}/></label><label>Trß║ú xe (GMT+7)<input required className={field} type="datetime-local" disabled={busy} value={end} onChange={e=>{setEnd(e.target.value);setAvailability(null);setPromotions([])}}/></label></div><button className={secondary} disabled={busy}>Kiß╗âm tra lß╗ïch</button></form><ErrorNotice error={error}/>{availability&&<div><p className={availability.isAvailable?'text-green-700':'text-red-700'}>{availability.isAvailable?'C├│ thß╗â thu├¬':'Kh├┤ng khß║ú dß╗Ñng'}</p>{availability.intervals.map((i,index)=><p key={index}>{formatDateTime(i.startAt)} ΓÇô {formatDateTime(i.endAt)}</p>)}</div>}{promotions.map(p=><p key={p.promotionId}>{p.code} ┬╖ {formatMoney(p.discountAmount)} ┬╖ B├ío gi├í x├íc nhß║¡n ─æiß╗üu kiß╗çn</p>)}<Link className={button} to={`/booking/checkout/${vehicleId}`}>─Éß║╖t xe</Link></section>
    <section className={panel}><h2 className="text-xl font-bold">─É├ính gi├í cß╗ºa kh├ích thu├¬</h2><ErrorNotice error={reviews.error}/>{reviews.data&&<>{reviews.data.items.length===0&&<p>Ch╞░a c├│ ─æ├ính gi├í.</p>}{reviews.data.items.map(r=><article key={r.reviewId} className="border-b pb-3"><p className="font-semibold">{r.renterDisplayName} ┬╖ {r.rating}/5</p><p>{r.comment}</p>{r.reply&&<p className="mt-2 rounded bg-slate-100 p-3">{r.reply.ownerDisplayName}: {r.reply.comment}</p>}</article>)}<Pagination page={reviewPage} total={reviews.data.totalPages} change={setReviewPage}/></>}</section>
  </>}</main>
}
