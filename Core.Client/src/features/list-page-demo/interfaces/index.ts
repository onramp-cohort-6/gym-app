import type { ColumnDef } from '@tanstack/react-table'
import type { ListPageState } from '@/components/ListPage/interfaces'
import type { IRole } from '@/domain/interfaces/IRole'

export interface RoleDemoValues {
    name: string
    description: string
    level: number
}

export interface RoleDemoFilters {
    /** Empty string means every level. */
    level: string
}

export interface ListPageDemoState {
    state: ListPageState<IRole, RoleDemoValues, RoleDemoFilters>
    columns: ColumnDef<IRole>[]
    levelOptions: { value: string; label: string }[]
}

export interface RoleDemoFormProps {
    item: IRole | null
    isSubmitting: boolean
    onSubmit: (values: RoleDemoValues) => Promise<boolean>
    onCancel: () => void
}

export interface RoleLevelFilterProps {
    value: string
    options: { value: string; label: string }[]
    onChange: (value: string) => void
}
