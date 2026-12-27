import { describe, expect, it } from 'vitest'
import { decodeApplicationServerKey } from './push-api'

describe('Web Push application server key', () => {
  it('decodes an uncompressed 65-byte base64url key', () => {
    const bytes = Uint8Array.from({ length: 65 }, (_, i) => i === 0 ? 4 : 255 - i)
    const encoded = btoa(String.fromCharCode(...bytes)).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '')
    expect(decodeApplicationServerKey(encoded)).toEqual(bytes)
  })

  it('rejects invalid key lengths', () => {
    expect(() => decodeApplicationServerKey('BA')).toThrow('Invalid server push key')
  })
})
