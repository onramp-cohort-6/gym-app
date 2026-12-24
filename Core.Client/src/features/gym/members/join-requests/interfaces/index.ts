import type { ReactNode } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import type { ListPageState } from '@/components/ListPage/interfaces'
import type { JoinRequestRowDto } from '@/infrastructure/api/gym/gymAdminApi'

/** The join-requests route takes only these two. */
export type JoinRequestStatus = 'Pending' | 'Rejected'

export interface JoinRequestFilters {
    status: JoinRequestStatus
}

export interface PendingDecision {
    kind: 'approve' | 'reject'
    request: JoinRequestRowDto
}

export interface JoinRequestsState {
    state: ListPageState<JoinRequestRowDto, never, JoinRequestFilters>
    columns: ColumnDef<JoinRequestRowDto>[]
    rowActions: (request: JoinRequestRowDto) => ReactNode
    unavailable: boolean
    /** Kept while the dialog closes, so its wording does not change. */
    decision: PendingDecision | null
    isConfirmOpen: boolean
    isSaving: boolean
    reason: string
    setReason: (reason: string) => void
    close: () => void
    confirm: () => void
}

export interface StatusFilterProps {
    value: JoinRequestStatus
    onChange: (status: JoinRequestStatus) => void
}

export type DecisionDialogProps = Pick<
    JoinRequestsState,
    | 'decision'
    | 'isConfirmOpen'
    | 'isSaving'
    | 'reason'
    | 'setReason'
    | 'close'
    | 'confirm'
>
