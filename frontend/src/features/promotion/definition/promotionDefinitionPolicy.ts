import type { PromotionScope, PromotionStatus } from '../../../shared/types/enums'
import type { PromotionAction, PromotionDefinitionDto, PromotionView } from './promotionDefinitionApi'

export const scopesFor = (view: PromotionView): PromotionScope[] => view === 'owner'
  ? ['ALL_OWNER_VEHICLES', 'SELECTED_VEHICLES'] : ['ALL_PLATFORM', 'SELECTED_VEHICLES']

export function canEditPromotion(view: PromotionView, row: PromotionDefinitionDto): boolean {
  return row.fundingSource === (view === 'owner' ? 'OWNER' : 'ADMIN') &&
    ['DRAFT', 'ACTIVE', 'INACTIVE'].includes(row.promotionStatus)
}

export function actionsFor(view: PromotionView, row: PromotionDefinitionDto, now = Date.now()): PromotionAction[] {
  const status: PromotionStatus = row.promotionStatus
  const actions: PromotionAction[] = []
  if (canEditPromotion(view, row)) {
    if (['DRAFT', 'INACTIVE'].includes(status) && Date.parse(row.endsAt) > now) actions.push('activate')
    if (status === 'ACTIVE') actions.push('deactivate')
    actions.push('delete')
  }
  if (view === 'admin') {
    if (status === 'ACTIVE' || status === 'INACTIVE') actions.push('suspend')
    if (status === 'SUSPENDED' && Date.parse(row.endsAt) > now) actions.push('reinstate')
  }
  return actions
}

export function fundingExposure(discount: number, max: number): number | null {
  const result = discount * max
  return Number.isSafeInteger(discount) && discount > 0 && Number.isInteger(max) && max >= 1 && max <= 100000 && Number.isSafeInteger(result) ? result : null
}
export const validGuid = (value: string) => /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(value) && value !== '00000000-0000-0000-0000-000000000000'
export function parseVehicleIds(value: string): string[] {
  const ids = value.split(/[\s,;]+/).filter(Boolean).map(x => x.toLowerCase())
  if (!ids.length || !ids.every(validGuid) || new Set(ids).size !== ids.length) throw new Error('ID xe không hợp lệ hoặc bị trùng.')
  return ids
}
export const toVietnamInput = (value: string) => new Date(Date.parse(value) + 7 * 3600000).toISOString().slice(0, 16)
