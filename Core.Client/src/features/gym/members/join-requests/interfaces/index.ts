import type { ReactNode } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import type { ListPageState } from '@/components/ListPage/interfaces'
import type {
    BlockedPersonDto,
    JoinRequestRowDto,
} from '@/infrastructure/api/gym/gymAdminApi'

/** `Pending` and `Rejected` are the join-requests route; `Blocked` is the blocked people list. */
export type JoinRequestStatus = 'Pending' | 'Rejected' | 'Blocked'

/** A blocked person is told apart by `blockedAt`. */
export type JoinRequestRow = JoinRequestRowDto | BlockedPersonDto

export interface JoinRequestFilters {
    status: JoinRequestStatus
}

export interface PendingDecision {
    kind: 'approve' | 'reject' | 'block' | 'unblock'
    request: JoinRequestRow
}

export interface JoinRequestsState {
    state: ListPageState<JoinRequestRow, never, JoinRequestFilters>
    columns: ColumnDef<JoinRequestRow>[]
    rowActions: (request: JoinRequestRow) => ReactNode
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
