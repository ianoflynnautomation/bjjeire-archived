import { render, screen, within, fireEvent } from '@testing-library/react'
import { describe, it, expect } from 'vitest'
import { GymCard } from './../gym-card/gym-card'
import {
  MOCK_GYM_FULL,
  MOCK_GYM_MINIMAL,
  MOCK_GYM_NO_WEBSITE,
} from './mocks/gym.mock'
import { GymCardTestIds } from '@/constants/gymDataTestIds'

function renderCard(gym = MOCK_GYM_FULL): HTMLElement {
  render(<GymCard gym={gym} />)
  return screen.getByRole('article', { name: new RegExp(gym.name, 'i') })
}

describe('GymCard Component', () => {
  describe('Positive Scenarios', () => {
    it('should render all sections with correct content for a full gym object', () => {
      const card = renderCard(MOCK_GYM_FULL)
      const expectedAddress = `${MOCK_GYM_FULL.location.address} (${MOCK_GYM_FULL.location.venue})`

      const name = within(card).getByRole('heading', {
        name: new RegExp(MOCK_GYM_FULL.name, 'i'),
        level: 3,
      })
      const addressLink = within(card).getByRole('link', {
        name: new RegExp(MOCK_GYM_FULL.location.address, 'i'),
      })
      const websiteLink = within(card).getByRole('link', {
        name: new RegExp(`visit website for ${MOCK_GYM_FULL.name}`, 'i'),
      })

      expect(name).toHaveTextContent(MOCK_GYM_FULL.name)
      expect(within(card).getByText(MOCK_GYM_FULL.status)).toBeInTheDocument()
      expect(
        within(card).getByText(`${MOCK_GYM_FULL.county} County`)
      ).toBeInTheDocument()
      expect(addressLink).toHaveTextContent(expectedAddress)
      expect(websiteLink).toBeInTheDocument()
      expect(websiteLink).toHaveAttribute('href', MOCK_GYM_FULL.website)
    })
  })

  describe('Negative Scenarios', () => {
    it('should render correctly with minimal gym data and hide optional sections', () => {
      const card = renderCard(MOCK_GYM_MINIMAL)

      const websiteButton = within(card).getByRole('button', {
        name: /no website available for community bjj club/i,
      })
      expect(
        within(card).getByRole('heading', {
          name: MOCK_GYM_MINIMAL.name,
          level: 3,
        })
      ).toBeInTheDocument()
      expect(within(card).getByText('Pending Approval')).toBeInTheDocument()
      expect(websiteButton).toBeDisabled()
      expect(websiteButton).toHaveTextContent('Website Unavailable')
    })
  })

  describe('Edge Cases', () => {
    it('should disable the website link if the website URL is missing', () => {
      const card = renderCard(MOCK_GYM_NO_WEBSITE)
      const websiteButton = within(card).getByRole('button', {
        name: /no website available for elite fighters academy/i,
      })

      expect(
        within(card).getByRole('heading', {
          name: new RegExp(MOCK_GYM_NO_WEBSITE.name, 'i'),
          level: 3,
        })
      ).toBeInTheDocument()
      expect(websiteButton.tagName).toBe('BUTTON')
      expect(websiteButton).toBeDisabled()
    })

    it('should correctly display a non-active status like "Pending Approval"', () => {
      const card = renderCard(MOCK_GYM_MINIMAL)

      expect(within(card).getByText('Pending Approval')).toBeInTheDocument()
      expect(within(card).queryByText('Active')).not.toBeInTheDocument()
    })

    it('should render without an affiliation section if affiliation data is missing', () => {
      const gymWithoutAffiliation = {
        ...MOCK_GYM_FULL,
        id: 'gym-no-affiliation',
        affiliation: undefined,
      }
      const card = renderCard(gymWithoutAffiliation)

      expect(
        within(card).getByRole('heading', {
          name: new RegExp(MOCK_GYM_FULL.name, 'i'),
          level: 3,
        })
      ).toBeInTheDocument()
    })
  })

  describe('Image', () => {
    const imageName = new RegExp(
      `exterior or interior of ${MOCK_GYM_FULL.name}`,
      'i'
    )

    it('should render the gym image with descriptive alt text when imageUrl is present', () => {
      const card = renderCard(MOCK_GYM_FULL)
      const img = within(card).getByRole('img', { name: imageName })

      expect(img).toBeInTheDocument()
      expect(img).toHaveAttribute(
        'alt',
        `Exterior or interior of ${MOCK_GYM_FULL.name}`
      )
      expect(
        within(card).queryByTestId(GymCardTestIds.IMAGE_FALLBACK)
      ).not.toBeInTheDocument()
    })

    it('should show the fallback when imageUrl is absent', () => {
      const card = renderCard(MOCK_GYM_MINIMAL)

      expect(within(card).queryByRole('img')).not.toBeInTheDocument()
      expect(
        within(card).getByTestId(GymCardTestIds.IMAGE_FALLBACK)
      ).toBeInTheDocument()
    })

    it('should render the image with a srcSet pointing to thumbnail and full-size URLs', () => {
      const card = renderCard(MOCK_GYM_FULL)
      const img = within(card).getByRole('img', { name: imageName })

      expect(img).toHaveAttribute('srcset')
      expect(img.getAttribute('srcset')).toContain(MOCK_GYM_FULL.thumbnailUrl)
      expect(img.getAttribute('srcset')).toContain(MOCK_GYM_FULL.imageUrl)
    })

    it('should show a skeleton while the image has not yet loaded', () => {
      const card = renderCard(MOCK_GYM_FULL)

      expect(
        within(card).getByTestId(GymCardTestIds.IMAGE_SKELETON)
      ).toBeInTheDocument()
    })

    it('should hide the skeleton once the image has loaded', () => {
      const card = renderCard(MOCK_GYM_FULL)
      const img = within(card).getByRole('img', { name: imageName })

      fireEvent.load(img)

      expect(
        within(card).queryByTestId(GymCardTestIds.IMAGE_SKELETON)
      ).not.toBeInTheDocument()
    })

    it('should show the fallback and hide the image when the image fails to load', () => {
      const card = renderCard(MOCK_GYM_FULL)
      const img = within(card).getByRole('img', { name: imageName })

      fireEvent.error(img)

      expect(within(card).queryByRole('img')).not.toBeInTheDocument()
      expect(
        within(card).getByTestId(GymCardTestIds.IMAGE_FALLBACK)
      ).toBeInTheDocument()
    })
  })
})
