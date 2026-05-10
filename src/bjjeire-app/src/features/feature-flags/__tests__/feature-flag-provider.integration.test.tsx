import { http, HttpResponse } from 'msw'
import { describe, it, expect, beforeAll, afterAll, afterEach } from 'vitest'
import { API_ROUTES } from '@/config/api-routes'
import { server } from '@/testing/msw/server'
import { DEFAULT_FLAGS } from '../definitions'
import {
  loadFeatureFlags,
  resolveFlags,
  TEST_OVERRIDES_GLOBAL,
} from '../resolve'

const API = `http://localhost${API_ROUTES.featureFlags}`

beforeAll(() => server.listen({ onUnhandledRequest: 'error' }))
afterAll(() => server.close())
afterEach(() => {
  server.resetHandlers()
  delete (globalThis as Record<string, unknown>)[TEST_OVERRIDES_GLOBAL]
})

describe('resolveFlags (pure)', () => {
  it('returns DEFAULT_FLAGS when no layers are supplied', () => {
    expect(resolveFlags([])).toEqual(DEFAULT_FLAGS)
  })

  it('applies layers in precedence order — later layers override earlier', () => {
    const result = resolveFlags([
      { Gyms: true, Stores: true },
      { Stores: false },
    ])
    expect(result.Gyms).toBe(true)
    expect(result.Stores).toBe(false)
  })

  it('preserves DEFAULT_FLAGS for keys absent from every layer', () => {
    const result = resolveFlags([{ Gyms: true }])
    expect(result.BjjEvents).toBe(DEFAULT_FLAGS.BjjEvents)
    expect(result.Competitions).toBe(DEFAULT_FLAGS.Competitions)
  })
})

describe('loadFeatureFlags (boot loader)', () => {
  it('merges API response into DEFAULT_FLAGS', async () => {
    server.use(
      http.get(API, () => HttpResponse.json({ BjjEvents: true, Gyms: true }))
    )
    const flags = await loadFeatureFlags()
    expect(flags.BjjEvents).toBe(true)
    expect(flags.Gyms).toBe(true)
    expect(flags.Stores).toBe(DEFAULT_FLAGS.Stores)
  })

  it('falls back to DEFAULT_FLAGS when the API request fails', async () => {
    server.use(http.get(API, () => HttpResponse.json(null, { status: 500 })))
    const flags = await loadFeatureFlags()
    expect(flags).toEqual(DEFAULT_FLAGS)
  })

  it('lets the test override global win over API + defaults', async () => {
    server.use(http.get(API, () => HttpResponse.json({ Gyms: false })))
    ;(globalThis as Record<string, unknown>)[TEST_OVERRIDES_GLOBAL] = {
      Gyms: true,
      Stores: true,
    }
    const flags = await loadFeatureFlags()
    expect(flags.Gyms).toBe(true)
    expect(flags.Stores).toBe(true)
  })

  it('drops unknown keys returned by a stale backend', async () => {
    server.use(
      http.get(API, () => HttpResponse.json({ Gyms: true, RetiredFlag: true }))
    )
    const flags = await loadFeatureFlags()
    expect(flags.Gyms).toBe(true)
    expect((flags as Record<string, unknown>).RetiredFlag).toBeUndefined()
  })

  it('coerces non-boolean values from a stale backend to defaults', async () => {
    server.use(http.get(API, () => HttpResponse.json({ Gyms: 'yes' })))
    const flags = await loadFeatureFlags()
    expect(flags.Gyms).toBe(DEFAULT_FLAGS.Gyms)
  })
})
