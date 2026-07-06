import { PricingType } from '@/types/event'
import type { OrganizerDto } from '@/types/event'
import type { CalculatedPrice } from '@/utils/price-calculator'
import { uiContent } from '@/config/ui-content'

const { card: eventCard } = uiContent.events

function getUnitText(
  unit: CalculatedPrice['unit'],
  originalPricingType?: PricingType
): string {
  // A weekly total (recurring schedule with no fixed dates) overrides the
  // per-day/per-session wording — the amount shown is the cost of one week
  if (unit === 'weekly') {
    return eventCard.pricingPerWeek
  }
  switch (originalPricingType) {
    case PricingType.PerDay:
      return eventCard.pricingPerDay
    case PricingType.PerSession:
      return eventCard.pricingPerSession
    default:
      return ''
  }
}

export function formatPricingDisplay(
  calculatedPrice: CalculatedPrice,
  originalPricingType?: PricingType
): string {
  if (originalPricingType === PricingType.Free) {
    return eventCard.pricingFree
  }
  if (calculatedPrice.total === 0 && originalPricingType === undefined) {
    return eventCard.pricingUnavailable
  }
  const formattedTotal = calculatedPrice.total.toFixed(2)
  const currencyDisplay = calculatedPrice.currency ?? ''
  const unitText = getUnitText(calculatedPrice.unit, originalPricingType)
  return `${currencyDisplay ? currencyDisplay + ' ' : ''}${formattedTotal}${unitText ? ' ' + unitText : ''}`.trim()
}

function parseWebsiteHostname(website: string): string | undefined {
  for (const candidate of [website, `https://${website}`]) {
    try {
      const { hostname } = new URL(candidate)
      // Require a dot so bare strings like 'not-a-url' don't parse as hosts
      if (hostname.includes('.')) {
        return hostname.replace(/^www\./, '')
      }
    } catch {
      // try the next candidate
    }
  }
  return undefined
}

export function formatOrganiserDisplay(
  organiser?: OrganizerDto
): string | undefined {
  if (!organiser || (!organiser.name && !organiser.website)) {
    return undefined
  }
  const { website, name } = organiser
  if (website) {
    return (
      parseWebsiteHostname(website) ??
      (name || website.replace(/^https?:\/\//, '').replace(/^www\./, ''))
    )
  }
  return name
}
