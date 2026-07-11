import { render } from 'vitest-browser-react'
import { userEvent, page } from '@vitest/browser/context'
import { describe, it, expect, vi } from 'vitest'
import { EventFilters } from '../event-filters/event-filters'
import { ButtonGroupFilterTestIds } from '@/constants/commonDataTestIds'
import { BjjEventType } from '@/types/event'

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
  describe('Tab sequence — enabled', () => {
    it('all event type buttons are in Tab order', async () => {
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
  })

  describe('Tab sequence — disabled', () => {
    it('no event type button receives focus via Tab when filters are disabled', async () => {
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
    it('pressing Space on a focused event type button calls onTypesChange', async () => {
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

    it('pressing Enter on a focused event type button calls onTypesChange', async () => {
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

  describe('Multi-select behaviour', () => {
    it('clicking an unselected type adds it to the selection', async () => {
      const onTypesChange = vi.fn()
      const screen = await render(
        <EventFilters
          {...defaultProps}
          selectedTypes={[BjjEventType.OpenMat]}
          onTypesChange={onTypesChange}
        />
      )

      // Buttons: [All, Open Mat, Seminar, Camp, Other]
      const seminarButton = screen
        .getByTestId(ButtonGroupFilterTestIds.BUTTON)
        .nth(2)
      await seminarButton.click()

      expect(onTypesChange).toHaveBeenCalledWith([
        BjjEventType.OpenMat,
        BjjEventType.Seminar,
      ])
    })

    it('clicking a selected type removes it from the selection', async () => {
      const onTypesChange = vi.fn()
      const screen = await render(
        <EventFilters
          {...defaultProps}
          selectedTypes={[BjjEventType.OpenMat, BjjEventType.Seminar]}
          onTypesChange={onTypesChange}
        />
      )

      const openMatButton = screen
        .getByTestId(ButtonGroupFilterTestIds.BUTTON)
        .nth(1)
      await openMatButton.click()

      expect(onTypesChange).toHaveBeenCalledWith([BjjEventType.Seminar])
    })

    it('clicking the All chip clears the selection', async () => {
      const onTypesChange = vi.fn()
      const screen = await render(
        <EventFilters
          {...defaultProps}
          selectedTypes={[BjjEventType.OpenMat, BjjEventType.Camp]}
          onTypesChange={onTypesChange}
        />
      )

      const allButton = screen
        .getByTestId(ButtonGroupFilterTestIds.BUTTON)
        .first()
      await allButton.click()

      expect(onTypesChange).toHaveBeenCalledWith([])
    })
  })

  describe('aria-pressed state', () => {
    it('All chip is pressed when nothing is selected, others are not', async () => {
      const screen = await render(
        <EventFilters {...defaultProps} selectedTypes={[]} />
      )

      const typeButtons = screen
        .getByTestId(ButtonGroupFilterTestIds.BUTTON)
        .elements()
      expect(typeButtons[0]).toHaveAttribute('aria-pressed', 'true')
      typeButtons
        .slice(1)
        .forEach(btn => expect(btn).toHaveAttribute('aria-pressed', 'false'))
    })

    it('each selected type is pressed and the All chip is not', async () => {
      const screen = await render(
        <EventFilters
          {...defaultProps}
          selectedTypes={[BjjEventType.OpenMat, BjjEventType.Camp]}
        />
      )

      const typeButtons = screen
        .getByTestId(ButtonGroupFilterTestIds.BUTTON)
        .elements()
      // Buttons: [All, Open Mat, Seminar, Camp, Other]
      expect(typeButtons[0]).toHaveAttribute('aria-pressed', 'false')
      expect(typeButtons[1]).toHaveAttribute('aria-pressed', 'true')
      expect(typeButtons[2]).toHaveAttribute('aria-pressed', 'false')
      expect(typeButtons[3]).toHaveAttribute('aria-pressed', 'true')
      expect(typeButtons[4]).toHaveAttribute('aria-pressed', 'false')
    })
  })
})
