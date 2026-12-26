import type { ColumnDef } from '@tanstack/react-table'
import type {
    ListPageFormContext,
    ListPageState,
} from '@/components/ListPage/interfaces'
import type { PagedListState } from '@/hooks/usePagedList'
import type {
    ComebackCaseDto,
    ComebackCaseStatus,
    ComebackRuleDto,
    SaveComebackRuleRequest,
} from '@/infrastructure/api/gym/comebackApi'

export type ComebackTab = 'candidates' | 'rules'

export interface SelectOption {
    value: string
    label: string
}

export interface CandidateFilters {
    /** Empty string means every status. */
    status: ComebackCaseStatus | ''
    /** Empty string means every rule. */
    ruleId: string
}

/** The decision waiting in a dialog; null when none is open. */
export type CandidateDecision = 'approve' | 'reject' | null

export interface CandidatesState {
    list: PagedListState<ComebackCaseDto>
    columns: ColumnDef<ComebackCaseDto>[]
    filters: CandidateFilters
    statusOptions: SelectOption[]
    ruleOptions: SelectOption[]
    setFilters: (patch: Partial<CandidateFilters>) => void
    setPageSize: (size: number) => void
    /** Only pending cases can be picked, so the checkboxes show for that filter only. */
    selectable: boolean
    selectedCount: number
    isSelected: (row: ComebackCaseDto) => boolean
    select: (checked: boolean, rows: ComebackCaseDto[]) => void
    clearSelection: () => void
    decision: CandidateDecision
    ask: (decision: CandidateDecision) => void
    /** The text of the share of cases that get no message, such as "20" or "10-20". */
    holdoutPercent: string
    message: string
    setMessage: (message: string) => void
    isSaving: boolean
    confirm: () => void
}

export interface RulesState {
    state: ListPageState<ComebackRuleDto, SaveComebackRuleRequest>
    columns: ColumnDef<ComebackRuleDto>[]
}

export interface ComebackState {
    tab: ComebackTab
    setTab: (tab: ComebackTab) => void
    candidates: CandidatesState
    rules: RulesState
    unavailable: boolean
}

export interface CandidatesProps {
    candidates: CandidatesState
}

export interface RulesProps {
    rules: RulesState
}

export type RuleFormProps = ListPageFormContext<
    ComebackRuleDto,
    SaveComebackRuleRequest
>

export type RuleNumberField =
    | 'inactiveDays'
    | 'minStreakWeeks'
    | 'lookbackDays'
    | 'cooldownDays'
    | 'holdoutPercent'

export type RuleFields = Record<RuleNumberField, string> & {
    name: string
    messageTemplate: string
    isEnabled: boolean
}

export interface RuleFormState {
    fields: RuleFields
    errors: Partial<Record<keyof RuleFields, string>>
    set: <K extends keyof RuleFields>(key: K, value: RuleFields[K]) => void
    save: () => void
}
