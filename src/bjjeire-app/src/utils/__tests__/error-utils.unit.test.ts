import { describe, it, expect } from 'vitest'
import { formatFetchError } from '../error-utils'

const DEFAULT_MSG = 'An unexpected error occurred. Please try again.'
const NETWORK_MSG =
  'Could not connect to the server. Please check your internet connection and try again.'

describe('formatFetchError', () => {
  it('returns default message for null', () => {
    expect(formatFetchError(null)).toBe(DEFAULT_MSG)
  })

  it('returns default message for undefined', () => {
    expect(formatFetchError(undefined)).toBe(DEFAULT_MSG)
  })

  it('returns the Error message for a generic Error', () => {
    expect(formatFetchError(new Error('Something broke'))).toBe(
      'Something broke'
    )
  })

  it('returns network message for "failed to fetch" errors', () => {
    expect(formatFetchError(new Error('Failed to fetch'))).toBe(NETWORK_MSG)
  })

  it('returns network message for NetworkError in message', () => {
    expect(
      formatFetchError(new Error('NetworkError when attempting to fetch'))
    ).toBe(NETWORK_MSG)
  })

  it('returns network message for Safari "Load failed" fetch errors', () => {
    const err = new TypeError('Load failed')
    expect(formatFetchError(err)).toBe(NETWORK_MSG)
  })

  it('returns the message for a TypeError unrelated to fetch failures', () => {
    const err = new TypeError(
      "Cannot read properties of undefined (reading 'name')"
    )
    expect(formatFetchError(err)).toBe(
      "Cannot read properties of undefined (reading 'name')"
    )
  })

  it('returns network message for axios network errors (ERR_NETWORK)', () => {
    const err = Object.assign(new Error('Network Error'), {
      name: 'AxiosError',
      code: 'ERR_NETWORK',
    })
    expect(formatFetchError(err)).toBe(NETWORK_MSG)
  })

  it('returns the status message for axios HTTP errors (not the network message)', () => {
    const err = Object.assign(
      new Error('Request failed with status code 500'),
      { name: 'AxiosError', code: 'ERR_BAD_RESPONSE' }
    )
    expect(formatFetchError(err)).toBe('Request failed with status code 500')
  })

  it('returns the string directly for string errors', () => {
    expect(formatFetchError('custom error string')).toBe('custom error string')
  })

  it('returns default message for unknown object types', () => {
    expect(formatFetchError({ code: 500 })).toBe(DEFAULT_MSG)
  })

  it('returns default message for a number', () => {
    expect(formatFetchError(404)).toBe(DEFAULT_MSG)
  })
})
