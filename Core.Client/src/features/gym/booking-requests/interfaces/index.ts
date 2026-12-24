import type { ColumnDef } from '@tanstack/react-table'
import type { ListPageState } from '@/components/ListPage/interfaces'
import type {
    BookingServiceOption,
    BookingStatus,
    SetBookingStatusRequest,
    StaffBookingDto,
} from '@/infrastructure/api/gym/bookingApi'

export type BookingFilters = {
    status: BookingStatus | ''
    /** Picked calendar days; they are sent as gym-local dates. */
    from: Date | null
    to: Date | null
    serviceId: string
    /** Taken from the page address, not from a control. */
    sessionId: string
    userId: string
}

export type BookingMoveKind =
    | 'approve'
    | 'reject'
    | 'cancel'
    | 'acceptCancel'
    | 'keep'
    | 'attended'
    | 'noShow'

export interface BookingMove {
    kind: BookingMoveKind
    target: SetBookingStatusRequest['status']
}

export interface PendingBookingMove {
    move: BookingMove
    booking: StaffBookingDto
}

export interface BookingRequestsState {
    state: ListPageState<StaffBookingDto, never, BookingFilters>
    columns: ColumnDef<StaffBookingDto>[]
    rowActions: (booking: StaffBookingDto) => React.ReactNode
    services: BookingServiceOption[]
    unavailable: boolean
    pending: PendingBookingMove | null
    isConfirmOpen: boolean
    isSaving: boolean
    note: string
    setNote: (note: string) => void
    clearLinkedFilter: (key: 'sessionId' | 'userId') => void
    close: () => void
    confirm: () => void
}

export interface BookingFiltersProps {
    filters: BookingFilters
    services: BookingServiceOption[]
    onChange: (patch: Partial<BookingFilters>) => void
    onClearLinked: (key: 'sessionId' | 'userId') => void
}
