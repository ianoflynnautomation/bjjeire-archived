import { render, screen } from '@testing-library/react'
import { describe, it, expect } from 'vitest'
import { EventDetails } from '../event-card/event-details'
import { MOCK_EVENT_FULL, MOCK_EVENT_MINIMAL } from './mocks/bjjevent.mocks'
import type { BjjEventDto } from '@/types/event'
import { BjjEventType, EventStatus, PricingType } from '@/types/event'
import { County } from '@/constants/counties'

const baseEvent = {
  id: 'test-id',
  name: 'Test Event',
  types: [BjjEventType.OpenMat],
  county: County.Dublin,
  status: EventStatus.Upcoming,
} as BjjEventDto

describe('EventDetails Component', () => {
  describe('Organiser', () => {
    it('renders organiser as a link when a website is present', () => {
      render(<EventDetails event={MOCK_EVENT_FULL} />)
      const link = screen.getByRole('link', {
        name: /visit organiser website for dublin open mat/i,
      })
      expect(link).toHaveAttribute('href', 'https://grapplingireland.ie')
      expect(link).toHaveAttribute('target', '_blank')
      expect(link).toHaveAttribute('rel', 'noopener noreferrer')
    })

    it('renders organiser as plain text when no website is present', () => {
      render(<EventDetails event={MOCK_EVENT_MINIMAL} />)
      expect(
        screen.queryByRole('link', { name: /visit organiser website/i })
      ).not.toBeInTheDocument()
      expect(screen.getByText(/Organised by: Cork BJJ/)).toBeInTheDocument()
    })

    it('hides organiser section when organiser is absent', () => {
      render(<EventDetails event={{ ...baseEvent }} />)
      expect(screen.queryByText(/Organised by/i)).not.toBeInTheDocument()
    })
  })

  describe('Location', () => {
    it('renders a map link when location is present', () => {
      render(<EventDetails event={MOCK_EVENT_FULL} />)
      const link = screen.getByRole('link', {
        name: /view dublin open mat location on google maps/i,
      })
      expect(link).toBeInTheDocument()
    })

    it('hides location section when location is absent', () => {
      render(<EventDetails event={{ ...baseEvent }} />)
      expect(
        screen.queryByRole('link', { name: /location on google maps/i })
      ).not.toBeInTheDocument()
    })
  })

  describe('Pricing', () => {
    it('shows "Free" for a free event', () => {
      render(<EventDetails event={MOCK_EVENT_FULL} />)
      expect(screen.getByText('Free')).toBeInTheDocument()
    })

    it('shows pricing amount for a flat-rate event', () => {
      render(<EventDetails event={MOCK_EVENT_MINIMAL} />)
      // MOCK_EVENT_MINIMAL has amount: 40 EUR FlatRate
      expect(screen.getByText(/EUR 40\.00/)).toBeInTheDocument()
    })

    it('renders one pricing row per option, with labels', () => {
      render(
        <EventDetails
          event={{
            ...MOCK_EVENT_FULL,
            types: [BjjEventType.Camp, BjjEventType.OpenMat],
            pricingOptions: [
              {
                type: PricingType.FlatRate,
                label: 'Full camp',
                amount: 275,
                currency: 'EUR',
              },
              {
                type: PricingType.PerDay,
                label: 'Day pass',
                appliesToTypes: [BjjEventType.OpenMat],
                amount: 110,
                durationDays: 1,
                currency: 'EUR',
              },
            ],
          }}
        />
      )
      expect(screen.getByText('Full camp: EUR 275.00')).toBeInTheDocument()
      expect(
        screen.getByText('Day pass: EUR 110.00 per day')
      ).toBeInTheDocument()
    })

    it('hides the pricing section when there are no pricing options', () => {
      render(<EventDetails event={{ ...baseEvent, pricingOptions: [] }} />)
      expect(screen.queryByText(/EUR/)).not.toBeInTheDocument()
      expect(screen.queryByText('Free')).not.toBeInTheDocument()
    })
  })
})
