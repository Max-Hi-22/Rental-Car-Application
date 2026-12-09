import { readData, queryString } from '../../booking/api/bookingApi'
import type { PagedDto } from '../../../shared/types/api'
import type { PromotionUpsertRequest } from '../../../shared/types/contracts'
import type { FundingSource, PromotionEffectiveStatus, PromotionScope, PromotionStatus } from '../../../shared/types/enums'

export type PromotionView = 'owner' | 'admin'
export type PromotionAction = 'activate' | 'deactivate' | 'delete' | 'suspend' | 'reinstate'
export interface PromotionDefinitionDto extends Omit<PromotionUpsertRequest, 'version' | 'code'> {
  promotionId: string
  creatorId: string
  ownerId: string | null
  code: string
  version: string
  fundingSource: FundingSource
  promotionStatus: PromotionStatus
  effectiveStatus: PromotionEffectiveStatus
  reservedCount: number
  consumedCount: number
  availableCount: number
  maximumFundingExposure: number
  promotionVersion: number
}
export interface PromotionFilters {
  q: string
  status: PromotionEffectiveStatus | ''
  scope: PromotionScope | ''
  fundingSource?: 'OWNER' | 'ADMIN' | ''
  ownerId?: string
}
const path = (view: PromotionView, id?: string) => `/${view}/promotions${id ? `/${encodeURIComponent(id)}` : ''}`
export const promotionDefinitionApi = {
  list: (view: PromotionView, filters: PromotionFilters, page: number, signal?: AbortSignal) =>
    readData<PagedDto<PromotionDefinitionDto>>(`${path(view)}${queryString({ ...filters, page, pageSize: 20 })}`, { signal }),
  detail: (view: PromotionView, id: string, signal?: AbortSignal) =>
    readData<PromotionDefinitionDto>(path(view, id), { signal }),
  create: (view: PromotionView, input: PromotionUpsertRequest, key: string) =>
    readData<PromotionDefinitionDto>(path(view), { method: 'POST', body: JSON.stringify(input), headers: { 'Idempotency-Key': key } }),
  update: (view: PromotionView, id: string, input: PromotionUpsertRequest) =>
    readData<PromotionDefinitionDto>(path(view, id), { method: 'PATCH', body: JSON.stringify(input) }),
  change: (view: PromotionView, id: string, action: PromotionAction, reason?: string) =>
    readData<PromotionDefinitionDto>(action === 'delete' ? path(view, id) : `${path(view, id)}/${action}`, {
      method: action === 'delete' ? 'DELETE' : 'POST',
      ...(reason === undefined ? {} : { body: JSON.stringify({ reason }) }),
    }),
}
