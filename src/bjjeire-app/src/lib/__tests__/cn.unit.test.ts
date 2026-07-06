import { describe, it, expect } from 'vitest'
import { cn } from '@/lib/cn'

describe('cn', () => {
  it('joins multiple class strings', () => {
    expect(cn('a', 'b')).toBe('a b')
  })

  it('drops falsy conditional values', () => {
    const isHidden = false as boolean
    expect(cn('base', isHidden && 'hidden', undefined, null, 'end')).toBe(
      'base end'
    )
  })

  it('resolves conflicting Tailwind classes in favour of the last one', () => {
    expect(cn('px-2 text-sm', 'px-4')).toBe('text-sm px-4')
  })

  it('merges object and array syntax', () => {
    expect(cn(['a', { b: true, c: false }])).toBe('a b')
  })
})
