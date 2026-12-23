import type { ColumnDef } from '@tanstack/react-table'
import type {
    ListPageFormContext,
    ListPageState,
} from '@/components/ListPage/interfaces'
import type {
    ServiceDto,
    ServiceKind,
    ServiceListItemDto,
} from '@/infrastructure/api/gym/servicesApi'

/** What the form holds. Numbers stay text while typing; an empty price means "Included". */
export interface ServiceFormValues {
    name: string
    kind: ServiceKind
    description: string
    durationMinutes: string
    defaultCapacity: string
    price: string
    requiresCoach: boolean
    requiresApproval: boolean
    isActive: boolean
}

export interface ServiceFilters {
    kind: ServiceKind | ''
}

export interface ServiceKindOption {
    value: ServiceKind | ''
    label: string
}

/** The full service behind the row being edited. */
export interface ServiceDetailState {
    service: ServiceDto | null
    isLoading: boolean
    hasFailed: boolean
    retry: () => void
}

export interface ServicesState {
    state: ListPageState<ServiceListItemDto, ServiceFormValues, ServiceFilters>
    columns: ColumnDef<ServiceListItemDto>[]
    detail: ServiceDetailState
    kindOptions: ServiceKindOption[]
}

export interface ServiceFormProps extends ListPageFormContext<
    ServiceListItemDto,
    ServiceFormValues
> {
    detail: ServiceDetailState
}

export interface ServiceKindFilterProps {
    value: ServiceKind | ''
    options: ServiceKindOption[]
    onChange: (kind: ServiceKind | '') => void
}
