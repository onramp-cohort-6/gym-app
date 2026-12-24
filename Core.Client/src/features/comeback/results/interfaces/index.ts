import type {
    ComebackGroupResultDto,
    ComebackResultsDto,
} from '@/infrastructure/api/gym/comebackApi'
import type { SelectOption } from '../../interfaces'

export interface ResultsFilters {
    /** Empty string means every rule. */
    ruleId: string
    /** Approval dates as the date input holds them (yyyy-mm-dd), or empty. */
    from: string
    to: string
}

export interface ResultsState {
    filters: ResultsFilters
    setFilters: (patch: Partial<ResultsFilters>) => void
    ruleOptions: SelectOption[]
    /** The end date is before the start date, so nothing is asked of the server. */
    badRange: boolean
    results: ComebackResultsDto | null
    isLoading: boolean
    hasFailed: boolean
    retry: () => void
    unavailable: boolean
}

export interface ResultsFiltersProps {
    filters: ResultsFilters
    ruleOptions: SelectOption[]
    badRange: boolean
    onChange: (patch: Partial<ResultsFilters>) => void
}

export interface GroupCardProps {
    title: string
    result: ComebackGroupResultDto
}
