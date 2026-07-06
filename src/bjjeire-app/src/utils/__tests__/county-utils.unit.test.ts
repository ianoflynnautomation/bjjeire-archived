import { describe, it, expect } from 'vitest'
import { getCountyDisplayLabel } from '@/utils/county-utils'
import { County } from '@/constants/counties'

describe('getCountyDisplayLabel', () => {
  it('returns undefined when county is undefined', () => {
    expect(getCountyDisplayLabel(undefined)).toBeUndefined()
  })

  it('returns undefined when county is "all"', () => {
    expect(getCountyDisplayLabel('all')).toBeUndefined()
  })

  it('returns undefined when county is "All" (case-insensitive)', () => {
    expect(getCountyDisplayLabel('All')).toBeUndefined()
  })

  it('returns the display label for a known county value', () => {
    expect(getCountyDisplayLabel(County.Dublin)).toBe('Dublin')
  })

  it('falls back to the raw value for an unknown county', () => {
    expect(getCountyDisplayLabel('Atlantis')).toBe('Atlantis')
  })
})
