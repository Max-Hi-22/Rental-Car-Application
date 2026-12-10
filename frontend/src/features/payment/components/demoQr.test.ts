import { describe, expect, it } from 'vitest'
import { demoQr } from './demoQr'

describe('local simulation QR', () => {
  it('produces a stable 29 x 29 symbol with a distinct payload for each session', () => {
    const first = demoQr('9da7d6ed-5a26-404d-b21e-70deb1db2efb')
    expect(first).toHaveLength(29)
    expect(first.every(row => row.length === 29)).toBe(true)
    expect(demoQr('9DA7D6ED5A26404DB21E70DEB1DB2EFB')).toEqual(first)
    expect(demoQr('00000000-0000-0000-0000-000000000001')).not.toEqual(first)
  })
  it('rejects arbitrary text or bank URLs', () => {
    expect(() => demoQr('https://example.com')).toThrow()
  })
})
