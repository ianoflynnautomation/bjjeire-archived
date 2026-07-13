import { render } from 'vitest-browser-react'
import { userEvent, page } from 'vitest/browser'
import { describe, it, expect, vi } from 'vitest'
import { EventFilters } from '../event-filters/event-filters'
import { ButtonGroupFilterTestIds } from '@/constants/commonDataTestIds'
import type { BjjEventType } from '@/types/event'

// These tests verify browser-native behaviors:
// 1. Disabled buttons are skipped by the browser's natural Tab sequence
// 2. Keyboard Space/Enter on a focused toggle button fires the handler
// (jsdom's userEvent.tab() does not always reliably skip disabled elements)
//
// Each test clicks document.body first to activate the page in Playwright headless —
// keyboard events (Tab) are only routed after at least one interaction.

const defaultProps = {
  selectedCity: 'all' as const,
  selectedTypes: [] as BjjEventType[],
  onCityChange: vi.fn(),
  onTypesChange: vi.fn(),
  disabled: false,
}

describe('EventFilters (browser)', () => {
  describe('Tab sequence', () => {
    it('given enabled filters, when tabbing through the page, then every event type button receives focus', async () => {
      const screen = await render(<EventFilters {...defaultProps} />)

      await page.elementLocator(document.body).click()
      await userEvent.tab()
      const typeButtons = screen
        .getByTestId(ButtonGroupFilterTestIds.BUTTON)
        .all()
      for (const button of typeButtons) {
        await userEvent.tab()
        await expect.element(button).toHaveFocus()
      }
    })

    it('given disabled filters, when tabbing through the page, then no event type button receives focus', async () => {
      const screen = await render(
        <EventFilters {...defaultProps} disabled={true} />
      )

      const typeButtons = screen
        .getByTestId(ButtonGroupFilterTestIds.BUTTON)
        .elements()
      typeButtons.forEach(btn => expect(btn).toBeDisabled())

      await page.elementLocator(document.body).click()
      for (let i = 0; i < typeButtons.length + 5; i++) {
        await userEvent.tab()
        expect(typeButtons).not.toContain(document.activeElement)
      }
    })
  })

  describe('Keyboard activation', () => {
    it('given a focused event type button, when Space is pressed, then the type selection handler fires', async () => {
      const onTypesChange = vi.fn()
      const screen = await render(
        <EventFilters {...defaultProps} onTypesChange={onTypesChange} />
      )

      await page.elementLocator(document.body).click()
      await userEvent.tab()
      await userEvent.tab()

      const firstTypeButton = screen
        .getByTestId(ButtonGroupFilterTestIds.BUTTON)
        .first()
      await expect.element(firstTypeButton).toHaveFocus()

      await userEvent.keyboard(' ')
      expect(onTypesChange).toHaveBeenCalledTimes(1)
    })

    it('given a focused event type button, when Enter is pressed, then the type selection handler fires', async () => {
      const onTypesChange = vi.fn()
      await render(
        <EventFilters {...defaultProps} onTypesChange={onTypesChange} />
      )

      await page.elementLocator(document.body).click()
      await userEvent.tab()
      await userEvent.tab()

      await userEvent.keyboard('{Enter}')
      expect(onTypesChange).toHaveBeenCalledTimes(1)
    })
  })
})
