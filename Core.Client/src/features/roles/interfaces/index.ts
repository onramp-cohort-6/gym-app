import type { IRole } from '@/domain/interfaces/IRole'
import type { IPermission } from '@/domain/interfaces/IPermission'

export type RoleFormValues = {
    name: string
    description: string
    level: number
    workspaceId?: string | null
    permissionNames: string[]
}

export type RolesTableData = {
    pageIndex: number
    pageSize: number
    query: string
    sort: { key: string; order: 'asc' | 'desc' }
}

export interface RolesState {
    roles: IRole[]
    total: number
    allPermissions: IPermission[]
    currentPermissionNames: string[]
    loading: boolean
    tableData: RolesTableData

    isFormOpen: boolean
    isAssignOpen: boolean
    isDeleteOpen: boolean
    selectedRole: IRole | null
    isSubmitting: boolean

    openCreate: () => void
    openEdit: (role: IRole) => void
    openAssign: (role: IRole) => void
    openDelete: (role: IRole) => void
    closeModals: () => void

    submitForm: (values: RoleFormValues) => Promise<void>
    submitAssign: (permissionNames: string[]) => Promise<void>
    confirmDelete: () => Promise<void>

    reload: () => Promise<void>
    handleSearch: (query: string) => void
    handleSort: (sort: { key: string; order: 'asc' | 'desc' }) => void
    handlePageChange: (page: number) => void
}

export interface RolesTableSectionProps {
    roles: IRole[]
    total: number
    tableData: RolesTableData
    loading: boolean
    onEdit: (role: IRole) => void
    onAssign: (role: IRole) => void
    onDelete: (role: IRole) => void
    onSort: (sort: { key: string; order: 'asc' | 'desc' }) => void
    onPageChange: (page: number) => void
}

export interface RoleFormModalProps {
    open: boolean
    role: IRole | null
    allPermissions: IPermission[]
    onClose: () => void
    onSubmit: (values: RoleFormValues) => Promise<void>
}

export interface AssignPermissionsModalProps {
    open: boolean
    role: IRole | null
    allPermissions: IPermission[]
    currentPermissionNames: string[]
    onClose: () => void
    onSubmit: (permissionNames: string[]) => Promise<void>
}

export interface DeleteRoleModalProps {
    open: boolean
    role: IRole | null
    onClose: () => void
    onConfirm: () => Promise<void>
}
