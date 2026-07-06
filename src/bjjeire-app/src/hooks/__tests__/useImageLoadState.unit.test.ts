import { renderHook, act } from '@testing-library/react'
import { describe, it, expect } from 'vitest'
import { useImageLoadState } from '@/hooks/useImageLoadState'

describe('useImageLoadState', () => {
  it('starts with no error and not loaded', () => {
    const { result } = renderHook(() => useImageLoadState())
    expect(result.current.hasError).toBe(false)
    expect(result.current.isLoaded).toBe(false)
  })

  it('marks the image as loaded when handleLoad fires', () => {
    const { result } = renderHook(() => useImageLoadState())

    act(() => {
      result.current.handleLoad()
    })

    expect(result.current.isLoaded).toBe(true)
    expect(result.current.hasError).toBe(false)
  })

  it('marks the image as errored when handleError fires', () => {
    const { result } = renderHook(() => useImageLoadState())

    act(() => {
      result.current.handleError()
    })

    expect(result.current.hasError).toBe(true)
    expect(result.current.isLoaded).toBe(false)
  })

  it('keeps stable handler references across re-renders', () => {
    const { result, rerender } = renderHook(() => useImageLoadState())
    const { handleLoad, handleError } = result.current

    rerender()

    expect(result.current.handleLoad).toBe(handleLoad)
    expect(result.current.handleError).toBe(handleError)
  })
})
