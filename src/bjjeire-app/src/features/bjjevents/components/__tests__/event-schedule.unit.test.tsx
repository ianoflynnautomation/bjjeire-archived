import { render, screen } from '@testing-library/react'
import { describe, it, expect } from 'vitest'
import { EventSchedule } from '../event-card/event-schedule'
import { ScheduleKind } from '@/types/event'
import type { BjjEventSessionDto } from '@/types/event'

const weeklySession = (day: string): BjjEventSessionDto => ({
  day,
  startTime: '10:00',
  endTime: '12:00',
})

describe('EventSchedule Component', () => {
  it('renders nothing when schedule is null', () => {
    const { container } = render(<EventSchedule schedule={null} />)
    expect(container).toBeEmptyDOMElement()
  })

  it('renders nothing when schedule is undefined', () => {
    const { container } = render(<EventSchedule schedule={undefined} />)
    expect(container).toBeEmptyDOMElement()
  })

  it('shows formatted startDate when only startDate is provided', () => {
    render(
      <EventSchedule
        schedule={{
          kind: ScheduleKind.FixedDates,
          startDate: '2026-04-01T10:00:00Z',
          sessions: [],
        }}
      />
    )
    expect(screen.getByText('April 1, 2026')).toBeInTheDocument()
  })

  it('shows date range when startDate and endDate differ', () => {
    render(
      <EventSchedule
        schedule={{
          kind: ScheduleKind.FixedDates,
          startDate: '2026-04-01T10:00:00Z',
          endDate: '2026-04-03T10:00:00Z',
          sessions: [],
        }}
      />
    )
    expect(
      screen.getByText('April 1, 2026 – April 3, 2026')
    ).toBeInTheDocument()
  })

  it('shows single date when startDate equals endDate', () => {
    render(
      <EventSchedule
        schedule={{
          kind: ScheduleKind.FixedDates,
          startDate: '2026-04-01T10:00:00Z',
          endDate: '2026-04-01T10:00:00Z',
          sessions: [],
        }}
      />
    )
    expect(screen.getByText('April 1, 2026')).toBeInTheDocument()
    expect(screen.queryByText(/–/)).not.toBeInTheDocument()
  })

  it('shows "Ends {date}" when only endDate is provided', () => {
    render(
      <EventSchedule
        schedule={{
          kind: ScheduleKind.FixedDates,
          endDate: '2026-04-05T10:00:00Z',
          sessions: [],
        }}
      />
    )
    expect(screen.getByText('Ends April 5, 2026')).toBeInTheDocument()
  })

  it('renders up to 3 weekly session rows', () => {
    render(
      <EventSchedule
        schedule={{
          kind: ScheduleKind.WeeklyRecurring,
          sessions: [
            weeklySession('Monday'),
            weeklySession('Wednesday'),
            weeklySession('Friday'),
          ],
        }}
      />
    )
    expect(screen.getByText(/Monday/)).toBeInTheDocument()
    expect(screen.getByText(/Wednesday/)).toBeInTheDocument()
    expect(screen.getByText(/Friday/)).toBeInTheDocument()
    expect(screen.queryByText(/more/)).not.toBeInTheDocument()
  })

  it('renders dated sessions with their titles', () => {
    render(
      <EventSchedule
        schedule={{
          kind: ScheduleKind.FixedDates,
          startDate: '2026-07-25T00:00:00Z',
          endDate: '2026-07-26T00:00:00Z',
          sessions: [
            {
              date: '2026-07-25T00:00:00Z',
              startTime: '10:00',
              endTime: '16:00',
              title: 'Day 1 — Gi',
            },
          ],
        }}
      />
    )
    expect(screen.getByText(/July 25, 2026: /)).toBeInTheDocument()
    expect(screen.getByText(/Day 1 — Gi/)).toBeInTheDocument()
  })

  it('shows "+N more" when more than 3 sessions exist', () => {
    render(
      <EventSchedule
        data-testid="sched"
        schedule={{
          kind: ScheduleKind.WeeklyRecurring,
          sessions: [
            weeklySession('Monday'),
            weeklySession('Tuesday'),
            weeklySession('Wednesday'),
            weeklySession('Thursday'),
            weeklySession('Friday'),
          ],
        }}
      />
    )
    expect(screen.getByText('+2 more')).toBeInTheDocument()
    // Only first 3 days rendered
    expect(screen.queryByText(/Thursday/)).not.toBeInTheDocument()
    expect(screen.queryByText(/Friday/)).not.toBeInTheDocument()
  })

  it('renders no session rows and no "more" text when sessions array is empty', () => {
    render(
      <EventSchedule
        schedule={{ kind: ScheduleKind.WeeklyRecurring, sessions: [] }}
      />
    )
    expect(screen.queryByText(/more/)).not.toBeInTheDocument()
    // No clock rows — container still mounts but is effectively empty
    const { container } = render(
      <EventSchedule
        schedule={{ kind: ScheduleKind.WeeklyRecurring, sessions: [] }}
      />
    )
    expect(container.querySelector('[data-testid^="sched-session"]')).toBeNull()
  })
})
