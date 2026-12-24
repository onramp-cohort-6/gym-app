import type { ReactNode } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import type {
    ListPageFormContext,
    ListPageState,
} from '@/components/ListPage/interfaces'
import type {
    CreateSubscriptionRequest,
    MembershipPlanDto,
    SubscriptionDto,
    SubscriptionStatus,
} from '@/infrastructure/api/gym/membershipApi'

export type SubscriptionFilters = { status: SubscriptionStatus | '' }

export type SubscriptionActionKind = 'freeze' | 'unfreeze' | 'cancel' | 'renew'

export interface PendingSubscriptionAction {
    kind: SubscriptionActionKind
    subscription: SubscriptionDto
}

export interface MemberOption {
    value: string
    label: string
}

/** The form's fields as typed. The discount stays text until it is saved, so an empty field is not read as 0. */
export interface AssignFormValues {
    userId: string
    planId: string
    startsOn: string
    discount: string
}

/** What the form needs besides its own fields. */
export interface AssignFormData {
    /** The plans that can still be assigned. */
    plans: MembershipPlanDto[]
    plansFailed: boolean
    loadMembers: (search: string) => Promise<MemberOption[]>
    /** Why the last member search found nothing, or empty when it worked. */
    lookupError: string
    today: string
    currency: string | null
}

export type AssignFormProps = ListPageFormContext<
    SubscriptionDto,
    CreateSubscriptionRequest
> &
    AssignFormData

export interface SubscriptionConfirmState {
    /** The question being asked. Kept while the dialog closes, so its text does not jump. */
    pending: PendingSubscriptionAction | null
    isOpen: boolean
    isSaving: boolean
    close: () => void
    confirm: () => void
}

export interface SubscriptionsState {
    state: ListPageState<
        SubscriptionDto,
        CreateSubscriptionRequest,
        SubscriptionFilters
    >
    columns: ColumnDef<SubscriptionDto>[]
    rowActions: (subscription: SubscriptionDto) => ReactNode
    confirmation: SubscriptionConfirmState
    form: AssignFormData
    unavailable: boolean
}

export interface StatusFilterProps {
    value: SubscriptionFilters['status']
    onChange: (status: SubscriptionFilters['status']) => void
}

export interface StatusTagProps {
    status: SubscriptionStatus
}
