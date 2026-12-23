import type { ColumnDef } from '@tanstack/react-table'
import type {
    ListPageFormContext,
    ListPageState,
} from '@/components/ListPage/interfaces'
import type {
    CheckInMethod,
    CheckInStatus,
    StaffCheckInDto,
} from '@/infrastructure/api/gym/checkInLogApi'

/** The log's filters. Dates are `yyyy-mm-dd` (what a date input holds); the request turns them into `ddMMyyyy`. */
export interface CheckInLogFilters {
    from: string
    to: string
    method: '' | CheckInMethod
    status: '' | CheckInStatus
}

/** What the correction form collects. */
export interface CorrectionValues {
    userId: string
    /** `yyyy-mm-dd` */
    date: string
    reason: string
}

export interface CheckInLogState {
    state: ListPageState<StaffCheckInDto, CorrectionValues, CheckInLogFilters>
    columns: ColumnDef<StaffCheckInDto>[]
    unavailable: boolean
    /** Newest date a correction may be logged for (today, from the browser clock). */
    today: string
}

export interface CheckInLogFiltersProps {
    filters: CheckInLogFilters
    onChange: (patch: Partial<CheckInLogFilters>) => void
}

export interface CorrectionFormProps extends ListPageFormContext<
    StaffCheckInDto,
    CorrectionValues
> {
    today: string
}
