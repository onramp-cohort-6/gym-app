import type { ColumnDef } from '@tanstack/react-table'
import type { Control, FieldErrors } from 'react-hook-form'
import type {
    ListPageFormContext,
    ListPageState,
} from '@/components/ListPage/interfaces'
import type {
    DayOfWeek,
    SpaceDto,
    SpaceHoursDto,
} from '@/infrastructure/api/gym/sessionsApi'

/** What the form holds. Numbers stay text while typing; an empty slot length means any length. */
export interface SpaceFormValues {
    name: string
    concurrentSessions: string
    slotMinutes: string
    isActive: boolean
    /** Gym-local `HH:mm` strings, as sent. A day may have several ranges or none. */
    hours: SpaceHoursDto[]
}

export interface SpacesState {
    state: ListPageState<SpaceDto, SpaceFormValues>
    columns: ColumnDef<SpaceDto>[]
}

export type SpaceFormProps = ListPageFormContext<SpaceDto, SpaceFormValues>

export interface OpeningHoursProps {
    control: Control<SpaceFormValues>
    errors: FieldErrors<SpaceFormValues>
}

export interface WeekDay {
    value: DayOfWeek
    label: string
}
