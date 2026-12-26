import type { ReactNode } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import type { ListPageState } from '@/components/ListPage/interfaces'
import type {
    ModerationActionType,
    ReportCaseDto,
    ReportCaseRowDto,
    ReportCaseStatus,
    ReportCasesQuery,
} from '@/infrastructure/api/gym/reportApi'

export type ReportTargetType = ReportCaseRowDto['targetType']

export interface ReportCaseFilters {
    /** Empty string means every status. */
    status: NonNullable<ReportCasesQuery['status']> | ''
    /** Empty string means every type. */
    targetType: NonNullable<ReportCasesQuery['targetType']> | ''
}

export interface FilterOption<T extends string> {
    value: T | ''
    label: string
}

/** The case in the drawer and what can be done with it. */
export interface ReportCaseDetailState {
    reportCase: ReportCaseDto | null
    isLoading: boolean
    hasFailed: boolean
    retry: () => void
    note: string
    setNote: (note: string) => void
    /** The action being saved; every button is off meanwhile. */
    runningAction: ModerationActionType | null
    /** The action waiting for "are you sure"; null when no dialog is open. */
    confirming: ModerationActionType | null
    /** Runs the action, or opens the confirmation first for the ones that cannot be taken back. */
    choose: (action: ModerationActionType) => void
    confirm: () => void
    cancelConfirm: () => void
}

export interface ReportCasesState {
    state: ListPageState<ReportCaseRowDto, never, ReportCaseFilters>
    columns: ColumnDef<ReportCaseRowDto>[]
    rowActions: (row: ReportCaseRowDto) => ReactNode
    detail: ReportCaseDetailState
    statusOptions: FilterOption<ReportCaseStatus>[]
    typeOptions: FilterOption<ReportTargetType>[]
}

export interface ReportCaseFiltersProps {
    filters: ReportCaseFilters
    statusOptions: FilterOption<ReportCaseStatus>[]
    typeOptions: FilterOption<ReportTargetType>[]
    onChange: (patch: Partial<ReportCaseFilters>) => void
}

export interface ReportCaseDetailProps {
    detail: ReportCaseDetailState
}

export interface CaseActionsProps {
    detail: ReportCaseDetailState
    reportCase: ReportCaseDto
}

export interface CaseStatusTagProps {
    status: ReportCaseStatus
}
