import type { ColumnDef } from '@tanstack/react-table'
import type { ListPageState } from '@/components/ListPage/interfaces'
import type {
    DoublePointsWindowDto,
    PointRuleDto,
    SaveDoublePointsWindowRequest,
} from '@/infrastructure/api/gym/pointsApi'

/** A rule row. The amount stays text while typed. */
export interface RuleRow extends PointRuleDto {
    draft: string
    isSaving: boolean
}

export interface RulesState {
    rules: RuleRow[]
    isLoading: boolean
    loadFailed: boolean
    setDraft: (code: string, draft: string) => void
    saveAmount: (code: string) => void
    setEnabled: (code: string, isEnabled: boolean) => void
}

export interface PointRulesState {
    rules: RulesState
    windows: ListPageState<DoublePointsWindowDto, SaveDoublePointsWindowRequest>
    columns: ColumnDef<DoublePointsWindowDto>[]
    unavailable: boolean
}

export interface RulesCardProps {
    rules: RulesState
}

export interface WindowFormProps {
    item: DoublePointsWindowDto | null
    isSubmitting: boolean
    onSubmit: (values: SaveDoublePointsWindowRequest) => Promise<boolean>
    onCancel: () => void
}

export interface WindowFields {
    name: string
    /** `datetime-local` values, in the browser's time zone. */
    startsAt: string
    endsAt: string
    multiplier: string
}
