import type { ColumnDef } from '@tanstack/react-table'
import type { ListPageState } from '@/components/ListPage/interfaces'
import type {
    CoachDto,
    DayOfWeek,
    TimeOffDto,
} from '@/infrastructure/api/gym/coachApi'

/** One block of the weekly grid while it is being edited. Times are gym-local `HH:mm`. */
export interface HoursBlock {
    /** Local key for React; never sent to the server. */
    key: string
    dayOfWeek: DayOfWeek
    startTime: string
    endTime: string
}

export type HoursBlockError = 'missing' | 'order' | 'overlap'

export interface TimeOffFormValues {
    startsAt: Date | null
    endsAt: Date | null
    reason: string
}

export interface TimeOffFilters {
    /** The coach whose page is open; empty until one is known. */
    coachId: string
}

export interface WeeklyHoursState {
    blocks: HoursBlock[]
    /** Problem per block key; a block without one is fine. */
    errors: Record<string, HoursBlockError>
    isLoading: boolean
    isSaving: boolean
    loadFailed: boolean
    isDirty: boolean
    addBlock: (day: DayOfWeek) => void
    changeBlock: (
        key: string,
        patch: Partial<Pick<HoursBlock, 'startTime' | 'endTime'>>,
    ) => void
    removeBlock: (key: string) => void
    save: () => Promise<void>
    discard: () => void
    reload: () => void
}

export interface AvailabilityPageState {
    /** True for staff who may open any coach (`services.manage`); a coach only ever sees their own. */
    canPickCoach: boolean
    coaches: CoachDto[]
    coachesFailed: boolean
    coachesLoading: boolean
    reloadCoaches: () => void
    coachId: string
    selectCoach: (coachId: string) => void
    weekly: WeeklyHoursState
    timeOff: ListPageState<TimeOffDto, TimeOffFormValues, TimeOffFilters>
    timeOffColumns: ColumnDef<TimeOffDto>[]
}

export interface CoachPickerProps {
    coaches: CoachDto[]
    value: string
    loading: boolean
    disabled: boolean
    onChange: (coachId: string) => void
}

export interface WeeklyGridProps {
    weekly: WeeklyHoursState
}

export interface TimeOffFormProps {
    isSubmitting: boolean
    onSubmit: (values: TimeOffFormValues) => Promise<boolean>
    onCancel: () => void
}
