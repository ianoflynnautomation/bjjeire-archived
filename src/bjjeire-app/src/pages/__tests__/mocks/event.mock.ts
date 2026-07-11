import type { BjjEventDto } from '@/types/event'
import {
  BjjEventType,
  EventStatus,
  PricingType,
  ScheduleKind,
} from '@/types/event'
import { County } from '@/constants/counties'

export const MOCK_EVENT_FULL: BjjEventDto = {
  id: 'event-id-100',
  name: 'Dublin Open Mat 2026',
  types: [BjjEventType.OpenMat],
  status: EventStatus.Upcoming,
  county: County.Dublin,
  organiser: {
    name: 'Dublin BJJ Association',
    website: 'https://dublinbjj.ie',
  },
  socialMedia: {
    instagram: 'https://instagram.com/dublinbjj',
    facebook: '',
    x: '',
    youTube: '',
  },
  location: {
    address: 'The National Sports Campus, Abbotstown, Dublin 15',
    venue: 'Sports Hall A',
    coordinates: {
      type: 'Point',
      coordinates: [-6.3574, 53.3792],
      latitude: 53.3792,
      longitude: -6.3574,
    },
  },
  schedule: {
    kind: ScheduleKind.FixedDates,
    startDate: '2026-04-15',
    endDate: '2026-04-15',
    sessions: [{ date: '2026-04-15', startTime: '10:00', endTime: '16:00' }],
  },
  pricingOptions: [{ type: PricingType.FlatRate, amount: 15, currency: 'EUR' }],
  eventUrl: 'https://dublinbjj.ie/open-mat-2026',
  imageUrl: 'https://example.com/images/dublin-open-mat.jpg',
  createdOnUtc: new Date().toISOString(),
  updatedOnUtc: new Date().toISOString(),
}

export const MOCK_EVENT_MINIMAL: BjjEventDto = {
  id: 'event-id-101',
  name: 'Cork Seminar',
  types: [BjjEventType.Seminar],
  status: EventStatus.RegistrationOpen,
  county: County.Cork,
  organiser: {
    name: 'Cork Grappling Club',
    website: 'https://corkgrappling.ie',
  },
  socialMedia: { instagram: '', facebook: '', x: '', youTube: '' },
  location: {
    address: '10 Patrick Street, Cork',
    venue: 'Community Centre',
    coordinates: {
      type: 'Point',
      coordinates: [-8.4863, 51.8969],
      latitude: 51.8969,
      longitude: -8.4863,
    },
  },
  schedule: {
    kind: ScheduleKind.FixedDates,
    startDate: '2026-05-01',
    endDate: null,
    sessions: [],
  },
  pricingOptions: [{ type: PricingType.Free, amount: 0, currency: 'EUR' }],
  eventUrl: 'https://corkgrappling.ie/seminar',
  imageUrl: 'https://example.com/images/cork-seminar.jpg',
}
