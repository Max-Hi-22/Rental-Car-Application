import { Navigate, useLocation, useParams } from 'react-router-dom'
import type { RentalQuoteDto } from '../../../shared/types/contracts'
import { formatMoney } from '../../../shared/utils/format'
export function QuoteAmounts({ quote }: { quote: RentalQuoteDto }) { return <dl className="grid grid-cols-2 gap-2 text-sm"><dt>Đơn giá / {quote.pricingMode==='HOURLY'?'giờ':'ngày'}</dt><dd className="text-right">{formatMoney(quote.unitRate)}</dd><dt>Số {quote.pricingMode==='HOURLY'?'giờ':'ngày'} tính tiền</dt><dd className="text-right">{quote.billableUnits}</dd><dt>Thời lượng thuê</dt><dd className="text-right">{quote.durationMinutes} phút</dd>{[['Giá gốc',quote.baseRentalFee],['Giảm giá',quote.discountAmount],['Tổng tiền thuê',quote.totalRentalFee],['Ứng trước',quote.advancePaymentAmount],['Còn lại',quote.remainingRentalFee]].map(([label,value])=><div key={label} className="contents"><dt>{label}</dt><dd className="text-right font-medium">{formatMoney(Number(value))}</dd></div>)}</dl> }
// Keep existing links/bookmarks working; checkout now lives on the vehicle detail page.
export function BookingCheckoutPage() {
  const { vehicleId = '' } = useParams()
  const { search } = useLocation()
  return <Navigate replace to={`/vehicles/${encodeURIComponent(vehicleId)}${search}`} />
}
