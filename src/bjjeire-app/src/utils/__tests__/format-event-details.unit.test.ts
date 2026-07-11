import { describe, it, expect } from 'vitest'
import {
  formatPricingDisplay,
  formatOrganiserDisplay,
} from '../format-event-details'

describe('formatPricingDisplay', () => {
  it('returns "Free" for a free price regardless of total', () => {
    expect(
      formatPricingDisplay({ total: 0, unit: 'free', currency: 'EUR' })
    ).toBe('Free')
  })

  it('returns unavailable message when no price is given', () => {
    expect(formatPricingDisplay(undefined)).toBe('Pricing details unavailable')
  })

  it('formats flat rate without unit suffix', () => {
    expect(
      formatPricingDisplay({ total: 100, unit: 'event', currency: 'EUR' })
    ).toBe('EUR 100.00')
  })

  it('appends "per day" for perDay prices', () => {
    expect(
      formatPricingDisplay({ total: 150, unit: 'perDay', currency: 'EUR' })
    ).toBe('EUR 150.00 per day')
  })

  it('appends "per session" for perSession prices', () => {
    expect(
      formatPricingDisplay({ total: 60, unit: 'perSession', currency: 'EUR' })
    ).toBe('EUR 60.00 per session')
  })

  it('appends "per week" when the calculated price is weekly', () => {
    expect(
      formatPricingDisplay({ total: 60, unit: 'weekly', currency: 'EUR' })
    ).toBe('EUR 60.00 per week')
  })

  it('prefixes the pricing option label when present', () => {
    expect(
      formatPricingDisplay({
        label: 'Day pass',
        total: 110,
        unit: 'perDay',
        currency: 'EUR',
      })
    ).toBe('Day pass: EUR 110.00 per day')
  })

  it('prefixes the label on free prices', () => {
    expect(
      formatPricingDisplay({
        label: 'Spectators',
        total: 0,
        unit: 'free',
        currency: 'EUR',
      })
    ).toBe('Spectators: Free')
  })

  it('omits currency prefix when currency is empty', () => {
    expect(
      formatPricingDisplay({ total: 50, unit: 'event', currency: '' })
    ).toBe('50.00')
  })
})

describe('formatOrganiserDisplay', () => {
  it('returns undefined when organiser is undefined', () => {
    expect(formatOrganiserDisplay(undefined)).toBeUndefined()
  })

  it('returns undefined when both name and website are absent', () => {
    expect(formatOrganiserDisplay({ name: '', website: '' })).toBeUndefined()
  })

  it('returns hostname without www when website is valid', () => {
    expect(
      formatOrganiserDisplay({
        name: 'Org',
        website: 'https://www.example.com',
      })
    ).toBe('example.com')
  })

  it('returns hostname without www when website has no scheme', () => {
    expect(
      formatOrganiserDisplay({ name: 'Org', website: 'www.example.com' })
    ).toBe('example.com')
  })

  it('returns hostname for a scheme-less bare domain', () => {
    expect(
      formatOrganiserDisplay({ name: '', website: 'example.com/team' })
    ).toBe('example.com')
  })

  it('returns name when website is invalid URL', () => {
    expect(
      formatOrganiserDisplay({ name: 'My Org', website: 'not-a-url' })
    ).toBe('My Org')
  })

  it('falls back to website string when name is empty and URL is invalid', () => {
    expect(formatOrganiserDisplay({ name: '', website: 'not-a-url' })).toBe(
      'not-a-url'
    )
  })

  it('returns name when no website is provided', () => {
    expect(formatOrganiserDisplay({ name: 'Solo Org', website: '' })).toBe(
      'Solo Org'
    )
  })
})
