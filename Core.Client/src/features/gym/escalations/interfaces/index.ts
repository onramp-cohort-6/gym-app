import type { ColumnDef } from '@tanstack/react-table'
import type { ListPageState } from '@/components/ListPage/interfaces'
import type {
    EscalationDto,
    EscalationRowDto,
    EscalationStatus,
} from '@/infrastructure/api/gym/assistantEscalationApi'

export interface EscalationOption<T extends string = string> {
    value: T
    label: string
}

export interface EscalationFilters {
    /** Empty means every status. */
    status: EscalationStatus | ''
}

/** The inbox creates and edits nothing through the list itself, so the drawer form has no values. */
export type EscalationListState = ListPageState<
    EscalationRowDto,
    never,
    EscalationFilters
>

/** The escalation open in the drawer, with the reply and the close reason being written. */
export interface OpenEscalationState {
    escalation: EscalationDto | null
    /** A text to show instead of the escalation, or null. */
    loadError: string | null
    retry: () => void
    reply: string
    setReply: (reply: string) => void
    reason: string
    setReason: (reason: string) => void
    /** True once staff asked to close, so the reason and the confirm button show. */
    isConfirmingClose: boolean
    setConfirmingClose: (isConfirming: boolean) => void
    /** The request that is running, or null. */
    pending: 'answer' | 'close' | null
    answer: () => Promise<void>
    close: () => Promise<void>
}

export interface EscalationsState {
    state: EscalationListState
    columns: ColumnDef<EscalationRowDto>[]
    statusOptions: EscalationOption<EscalationFilters['status']>[]
    opened: OpenEscalationState
}

export interface StatusFilterProps {
    value: EscalationFilters['status']
    options: EscalationOption<EscalationFilters['status']>[]
    onChange: (status: EscalationFilters['status']) => void
}

export type EscalationPanelProps = OpenEscalationState

export interface ConversationProps {
    messages: EscalationDto['recentMessages']
}

export type ReplyFormProps = Pick<
    OpenEscalationState,
    | 'reply'
    | 'setReply'
    | 'reason'
    | 'setReason'
    | 'isConfirmingClose'
    | 'setConfirmingClose'
    | 'pending'
    | 'answer'
    | 'close'
> & {
    /** The reply box started from a draft the assistant wrote. */
    hasDraft: boolean
}
