import type { ColumnDef } from '@tanstack/react-table'
import type { ListPageState } from '@/components/ListPage/interfaces'
import type {
    ReservationStatus,
    StaffReservationDto,
} from '@/infrastructure/api/gym/shopApi'

export type ReservationFilters = { status: ReservationStatus | '' }

export interface PendingReservationAction {
    kind: 'fulfil' | 'cancel'
    reservation: StaffReservationDto
}

export interface ShopReservationsState {
    state: ListPageState<StaffReservationDto, never, ReservationFilters>
    columns: ColumnDef<StaffReservationDto>[]
    rowActions: (reservation: StaffReservationDto) => React.ReactNode
    unavailable: boolean
    pending: PendingReservationAction | null
    isConfirmOpen: boolean
    isSaving: boolean
    close: () => void
    confirm: () => void
}

export interface StatusFilterProps {
    value: ReservationFilters['status']
    onChange: (status: ReservationFilters['status']) => void
}
