import type { ServiceListItemDto } from '@/infrastructure/api/gym/servicesApi'
import type {
    MemberRef,
    SpaceDto,
    StaffSessionDto,
} from '@/infrastructure/api/gym/sessionsApi'

/** The days on screen, as `ddMMyyyy` gym-local query values. */
export interface DateRange {
    from: string
    to: string
}

/** A calendar entry. `start` and `end` are gym wall-clock times with no zone. */
export interface SessionEvent {
    id: string
    title: string
    start: string
    end: string
    extendedProps: { eventColor: 'blue' | 'green' | 'red'; detail: string }
}

/** What the form holds: native date (`yyyy-mm-dd`) and time (`HH:mm`) input values, all gym-local. */
export interface SessionFormValues {
    serviceId: string
    coachUserId: string
    spaceId: string
    date: string
    time: string
    capacity: string
    repeatUntil: string
    notifyMembers: boolean
}

export interface SessionLookups {
    services: ServiceListItemDto[]
    spaces: SpaceDto[]
    coaches: MemberRef[]
}

export interface CancelChoice {
    wholeSeries: boolean
    notifyMembers: boolean
    reason: string
}

export interface SessionsState {
    events: SessionEvent[]
    lookups: SessionLookups
    isReady: boolean
    isLoading: boolean
    hasFailed: boolean
    retry: () => void
    setRange: (range: DateRange) => void
    isDrawerOpen: boolean
    /** The session being moved, or null while creating. */
    selected: StaffSessionDto | null
    openCreate: () => void
    openSession: (id: string) => void
    closeDrawer: () => void
    isSaving: boolean
    submit: (values: SessionFormValues) => Promise<void>
    isCancelOpen: boolean
    isCancelling: boolean
    openCancel: () => void
    closeCancel: () => void
    confirmCancel: (choice: CancelChoice) => Promise<void>
}

export interface SessionCalendarProps {
    events: SessionEvent[]
    onRangeChange: (range: DateRange) => void
    onSelect: (id: string) => void
}

export interface SessionFormProps {
    session: StaffSessionDto | null
    lookups: SessionLookups
    isSaving: boolean
    onSubmit: (values: SessionFormValues) => Promise<void>
    onClose: () => void
    onCancelSession: () => void
}

export interface CancelSessionDialogProps {
    isOpen: boolean
    /** True when the session belongs to a weekly series. */
    hasSeries: boolean
    isCancelling: boolean
    onConfirm: (choice: CancelChoice) => Promise<void>
    onClose: () => void
}
