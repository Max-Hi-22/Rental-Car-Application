import { beforeEach, describe, expect, it, vi } from 'vitest'
import { bookingApi, queryString } from './bookingApi'
import { toVietnamUtc } from '../components/bookingHelpers'
import type { CancellationEstimateDto } from '../../../shared/types/contracts'
const { request } = vi.hoisted(() => ({ request: vi.fn() }))
vi.mock('../../../shared/api/apiClient', () => ({ apiRequest: request, ApiClientError: Error }))
beforeEach(() => { request.mockReset(); request.mockResolvedValue({ success:true, data:{ bookingId:'booking-1' }, errors:[] }) })
describe('Booking frontend helpers', () => {
  it('converts Vietnam local time to UTC', () => { expect(toVietnamUtc('2026-12-08T19:00')).toBe('2026-12-08T12:00:00.000Z') })
  it('rejects invalid calendar days', () => { expect(() => toVietnamUtc('2026-02-30T08:00')).toThrow() })
  it('rejects empty time', () => { expect(() => toVietnamUtc('')).toThrow() })
  it('encodes filters and omits empty values', () => { expect(queryString({ q:'a b', page:2, status:'', other:undefined })).toBe('?q=a+b&page=2') })
  it('requests a fresh authoritative quote with selected dates and voucher, with abort support', async () => {
    const input = { vehicleId: 'vehicle-1', scheduledStartAt: '2026-12-10T01:00:00.000Z', scheduledEndAt: '2026-12-10T03:00:00.000Z', promotionCode: 'DEMO50' }
    const { signal } = new AbortController()
    await bookingApi.quote(input, signal)
    expect(request).toHaveBeenCalledWith('/bookings/quotes', { method: 'POST', body: JSON.stringify(input), signal })
  })
  it('uses the supplied idempotency key without calculating money', async () => {
    await bookingApi.submit({quoteId:'quote-1',collateralType:'CASH_15M',collateralAcknowledged:true},'same-key')
    expect(request).toHaveBeenCalledWith('/bookings', expect.objectContaining({ method:'POST', headers:{'Idempotency-Key':'same-key'}, body:JSON.stringify({quoteId:'quote-1',collateralType:'CASH_15M',collateralAcknowledged:true}) }))
  })
  it('sends the cancellation estimate from Payment without computing a fee', async () => {
    const estimate:CancellationEstimateDto={bookingId:'booking-1',canCancel:true,reasonCode:null,cancellationPolicyVersion:'CANCEL_V7',feeRateBps:777,eligibleAdvanceAmount:10000,cancellationFeeAmount:1234,estimatedRefundAmount:8766,isProvisional:true,calculatedAt:'2026-12-08T12:00:00Z'}
    await bookingApi.cancel('booking-1','Đổi kế hoạch',estimate,true)
    expect(request).toHaveBeenCalledWith('/bookings/booking-1/cancel',expect.objectContaining({method:'POST',body:JSON.stringify({reason:'Đổi kế hoạch',acceptedFeeAmount:1234,estimatePolicyVersion:'CANCEL_V7',acknowledgeProvisional:true})}))
  })
  it('does not send an empty body for owner acceptance',async()=>{
    await bookingApi.respond('booking-1',true,'','accept-key')
    expect(request).toHaveBeenCalledWith('/owner/bookings/booking-1/accept',{method:'POST',headers:{'Idempotency-Key':'accept-key'}})
  })
  it('releases a safety block with evidence timestamp without resolving the case', async () => {
    await bookingApi.releaseSafetyBlock('case-1', 'Đã kiểm tra phương tiện', '2026-12-08T12:00:00Z')
    expect(request).toHaveBeenCalledWith('/admin/booking-exceptions/case-1/release-safety-block', expect.objectContaining({ method:'POST', body:JSON.stringify({reason:'Đã kiểm tra phương tiện',knownSafeAt:'2026-12-08T12:00:00Z'}) }))
  })
})
