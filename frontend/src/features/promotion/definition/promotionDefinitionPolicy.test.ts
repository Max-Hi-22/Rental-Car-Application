import { describe, expect, it } from 'vitest'
import type { PromotionDefinitionDto } from './promotionDefinitionApi'
import { actionsFor, canEditPromotion, fundingExposure, parseVehicleIds, scopesFor, toVietnamInput } from './promotionDefinitionPolicy'
const row = { fundingSource: 'OWNER', promotionStatus: 'ACTIVE', endsAt: '2027-01-01T00:00:00Z' } as PromotionDefinitionDto
const now = Date.parse('2026-12-08T00:00:00Z')
describe('promotion definition', () => {
  it('limits scope by role', () => { expect(scopesFor('owner')).not.toContain('ALL_PLATFORM'); expect(scopesFor('admin')).not.toContain('ALL_OWNER_VEHICLES') })
  it('prevents Admin editing owner campaign', () => { expect(canEditPromotion('admin', row)).toBe(false); expect(actionsFor('admin', row, now)).toEqual(['suspend']) })
  it('allows owner deactivate and soft delete', () => { expect(actionsFor('owner', row, now)).toEqual(['deactivate', 'delete']) })
  it('prevents activation after expiry', () => { expect(actionsFor('owner', { ...row, promotionStatus: 'DRAFT' }, Date.parse(row.endsAt))).not.toContain('activate') })
  it('cannot revive deleted campaign', () => { expect(actionsFor('owner', { ...row, promotionStatus: 'DELETED' }, now)).toEqual([]) })
  it('suspension can only be reinstated by Admin', () => { expect(actionsFor('owner', { ...row, promotionStatus: 'SUSPENDED' }, now)).toEqual([]); expect(actionsFor('admin', { ...row, promotionStatus: 'SUSPENDED' }, now)).toEqual(['reinstate']) })
  it('computes safe funding exposure', () => { expect(fundingExposure(100000, 100)).toBe(10000000); expect(fundingExposure(Number.MAX_SAFE_INTEGER, 2)).toBeNull(); expect(fundingExposure(1, 100001)).toBeNull() })
  it('rejects invalid or duplicate IDs', () => { const id = 'abc00000-0000-0000-0000-000000000001'; expect(parseVehicleIds(id.toUpperCase())).toEqual([id]); expect(() => parseVehicleIds(`${id},${id}`)).toThrow(); expect(() => parseVehicleIds('bad')).toThrow() })
  it('displays VN time irrespective of browser zone', () => expect(toVietnamInput('2026-12-08T00:00:00Z')).toBe('2026-12-08T07:00'))
})
