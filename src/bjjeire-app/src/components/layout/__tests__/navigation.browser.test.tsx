import { render } from 'vitest-browser-react'
import { userEvent, page } from 'vitest/browser'
import { describe, it, expect } from 'vitest'
import Navigation from '../navigation'
import { NavigationTestIds } from '@/constants/commonDataTestIds'
import { makeFeatureFlagWrapper } from '@/testing/render-utils'

// These tests verify browser-native keyboard focus behavior (Tab order,
// :focus-visible) that jsdom cannot reliably model.
//
// Each test clicks document.body first to activate the page in Playwright headless —
// keyboard events (Tab) are only routed after at least one interaction.
//
// Both flags enabled so the nav has Events + Gyms + About links to interact with.
const wrapper = makeFeatureFlagWrapper({ BjjEvents: true, Gyms: true })

describe('Navigation (browser)', () => {
  describe('Keyboard focus — Tab order', () => {
    it('given the page loads, when the user presses Tab, then the logo link is the first stop', async () => {
      const screen = await render(<Navigation />, { wrapper })

      await page.elementLocator(document.body).click()
      await userEvent.tab()
      expect(document.activeElement).toBe(
        screen.getByTestId(NavigationTestIds.LOGO_LINK).element()
      )
    })

    it('given the mobile menu is open, when tabbing through the page, then every panel link receives focus', async () => {
      const screen = await render(<Navigation />, { wrapper })

      await userEvent.click(screen.getByTestId(NavigationTestIds.MOBILE_TOGGLE))

      const mobileLinks = screen
        .getByTestId(NavigationTestIds.MOBILE_LINK)
        .elements()
      const focusedElements: Element[] = []

      for (let i = 0; i < mobileLinks.length + 5; i++) {
        await userEvent.tab()
        if (document.activeElement) {
          focusedElements.push(document.activeElement)
        }
      }

      for (const link of mobileLinks) {
        expect(focusedElements).toContain(link)
      }
    })

    it('given the mobile menu is open, when a panel link is focused via keyboard Tab, then it matches :focus-visible', async () => {
      const screen = await render(<Navigation />, { wrapper })

      await userEvent.click(screen.getByTestId(NavigationTestIds.MOBILE_TOGGLE))

      const mobileLinks = screen
        .getByTestId(NavigationTestIds.MOBILE_LINK)
        .elements()
      let landed = false
      for (let i = 0; i < mobileLinks.length + 5; i++) {
        await userEvent.tab()
        if (mobileLinks.includes(document.activeElement as HTMLElement)) {
          landed = true
          expect(
            (document.activeElement as HTMLElement).matches(':focus-visible')
          ).toBe(true)
          break
        }
      }
      expect(landed).toBe(true)
    })
  })
})
