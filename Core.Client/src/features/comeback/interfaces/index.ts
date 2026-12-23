import type { ColumnDef } from '@tanstack/react-table'
import type {
    ListPageFormContext,
    ListPageState,
} from '@/components/ListPage/interfaces'
import type {
    ComebackRuleDto,
    SaveComebackRuleRequest,
} from '@/infrastructure/api/gym/comebackApi'

export interface RulesState {
    state: ListPageState<ComebackRuleDto, SaveComebackRuleRequest>
    columns: ColumnDef<ComebackRuleDto>[]
}

export interface ComebackState {
    rules: RulesState
    unavailable: boolean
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
