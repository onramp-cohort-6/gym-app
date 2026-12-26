import type { ColumnDef } from '@tanstack/react-table'
import type { ListPageState } from '@/components/ListPage/interfaces'
import type {
    GymMemberRowDto,
    GymMemberStatus,
} from '@/infrastructure/api/gym/gymAdminApi'

export interface MemberFilters {
    status: GymMemberStatus
    /** A role name; empty means every role. */
    role: string
}

export interface MemberFilterOption<T extends string = string> {
    value: T
    label: string
}

/** The list is read only, so there are no form values. */
export type MembersListState = ListPageState<
    GymMemberRowDto,
    never,
    MemberFilters
>

export interface MembersState {
    state: MembersListState
    columns: ColumnDef<GymMemberRowDto>[]
    statusOptions: MemberFilterOption<GymMemberStatus>[]
    roleOptions: MemberFilterOption[]
}

export interface MemberFiltersProps {
    filters: MemberFilters
    statusOptions: MemberFilterOption<GymMemberStatus>[]
    roleOptions: MemberFilterOption[]
    onChange: (patch: Partial<MemberFilters>) => void
}

export type MembersTab = 'members' | 'pending'

export interface MembersTabsState {
    tabs: MembersTab[]
    /** Undefined when the user may open neither. */
    active: MembersTab | undefined
    select: (tab: MembersTab) => void
}
