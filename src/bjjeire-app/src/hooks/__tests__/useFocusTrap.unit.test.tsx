import type { JSX } from 'react'
import { render, screen, fireEvent } from '@testing-library/react'
import { describe, it, expect, vi } from 'vitest'
import { useFocusTrap } from '@/hooks/useFocusTrap'

interface HarnessProps {
  isActive: boolean
  onClose: () => void
}

function TrapHarness({ isActive, onClose }: HarnessProps): JSX.Element {
  const dialogRef = useFocusTrap(isActive, onClose)

  return (
    <div>
      <button data-testid="outside">Outside</button>
      {isActive && (
        <div ref={dialogRef} data-testid="dialog">
          <button data-testid="first">First</button>
          <button data-testid="last">Last</button>
        </div>
      )}
    </div>
  )
}

describe('useFocusTrap', () => {
  it('calls onClose when Escape is pressed while active', () => {
    const onClose = vi.fn()
    render(<TrapHarness isActive onClose={onClose} />)

    fireEvent.keyDown(document, { key: 'Escape' })

    expect(onClose).toHaveBeenCalledOnce()
  })

  it('does not listen for Escape when inactive', () => {
    const onClose = vi.fn()
    render(<TrapHarness isActive={false} onClose={onClose} />)

    fireEvent.keyDown(document, { key: 'Escape' })

    expect(onClose).not.toHaveBeenCalled()
  })

  it('locks body scroll while active and restores it on deactivation', () => {
    const { unmount } = render(<TrapHarness isActive onClose={vi.fn()} />)

    expect(document.body.style.overflow).toBe('hidden')

    unmount()

    expect(document.body.style.overflow).toBe('')
  })

  it('wraps focus from the last to the first element on Tab', () => {
    render(<TrapHarness isActive onClose={vi.fn()} />)

    screen.getByTestId('last').focus()
    fireEvent.keyDown(document, { key: 'Tab' })

    expect(screen.getByTestId('first')).toHaveFocus()
  })

  it('wraps focus from the first to the last element on Shift+Tab', () => {
    render(<TrapHarness isActive onClose={vi.fn()} />)

    screen.getByTestId('first').focus()
    fireEvent.keyDown(document, { key: 'Tab', shiftKey: true })

    expect(screen.getByTestId('last')).toHaveFocus()
  })

  it('restores focus to the previously focused element on deactivation', () => {
    const { rerender } = render(
      <TrapHarness isActive={false} onClose={vi.fn()} />
    )

    screen.getByTestId('outside').focus()
    rerender(<TrapHarness isActive onClose={vi.fn()} />)
    rerender(<TrapHarness isActive={false} onClose={vi.fn()} />)

    expect(screen.getByTestId('outside')).toHaveFocus()
  })
})
