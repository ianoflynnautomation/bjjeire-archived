import { describe, it, expect, vi } from 'vitest'
import { scrollToTop } from '@/utils/scroll-utils'

describe('scrollToTop', () => {
  it('scrolls the window to the top with smooth behaviour', () => {
    const spy = vi.spyOn(globalThis, 'scrollTo').mockImplementation(() => {})

    scrollToTop()

    expect(spy).toHaveBeenCalledExactlyOnceWith({ top: 0, behavior: 'smooth' })
  })
})
