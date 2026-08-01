import { describe, expect, it } from 'vitest'
import { resolveApiBaseUrl } from './services/api'

declare global {
  interface Window {
    __VITE_API_URL__?: string
  }
}

describe('api base URL resolution', () => {
  it('uses window.__VITE_API_URL__ when present', () => {
    window.__VITE_API_URL__ = 'http://example.com'
    expect(resolveApiBaseUrl()).toBe('http://example.com')
  })

  it('falls back to empty string when token is missing', () => {
    delete window.__VITE_API_URL__
    expect(resolveApiBaseUrl()).toBe('')
  })
})
