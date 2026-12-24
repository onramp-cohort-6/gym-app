import type { ReactNode } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import type {
    ListPageFormContext,
    ListPageState,
} from '@/components/ListPage/interfaces'
import type {
    CreateMembershipPlanRequest,
    MembershipPlanDto,
} from '@/infrastructure/api/gym/membershipApi'

/** The form's fields as typed. Numbers stay text until they are saved, so an emptied field is not read as 0. */
export interface PlanFormValues {
    name: string
    description: string
    durationDays: string
    price: string
    sortOrder: string
}

export type PlanFormProps = ListPageFormContext<
    MembershipPlanDto,
    CreateMembershipPlanRequest
> & { currency: string | null }

export interface PlanArchiveState {
    /** The plan in the question. Kept while the dialog closes, so its text does not jump. */
    plan: MembershipPlanDto | null
    isOpen: boolean
    isSaving: boolean
    close: () => void
    confirm: () => void
}

export interface MembershipPlansState {
    state: ListPageState<MembershipPlanDto, CreateMembershipPlanRequest>
    columns: ColumnDef<MembershipPlanDto>[]
    rowActions: (plan: MembershipPlanDto) => ReactNode
    archive: PlanArchiveState
    currency: string | null
    unavailable: boolean
}
