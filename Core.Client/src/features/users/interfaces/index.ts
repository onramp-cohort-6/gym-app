import type { IUser } from '@/domain/interfaces/IUser'
import type { IRole } from '@/domain/interfaces/IRole'
import type { IWorkspace } from '@/domain/interfaces/IWorkspace'

export interface UsersTableData {
    pageIndex: number
    pageSize: number
    query: string
    sort: { key: string; order: 'asc' | 'desc' }
}

export interface UsersFilterData {
    status: string[]
    workspaceId: string[]
    roleId: string[]
}

export interface UsersState {
    users: IUser[]
    total: number
    roles: IRole[]
    workspaces: IWorkspace[]
    loading: boolean
    selectedUser: IUser | null
    isDeleteOpen: boolean
    isResetPasswordOpen: boolean
    tableData: UsersTableData
    filterData: UsersFilterData
    filterOpen: boolean
    selectedUsers: string[]
    isSuperAdmin: boolean
    currentUserId: string
    /** ids of users with a restore/toggle-active request in flight — no confirm modal backs those actions, so the row itself must show the pending state. */
    pendingUserIds: Set<string>
    openDelete: (user: IUser) => void
    openResetPassword: (user: IUser) => void
    handleToggleActive: (user: IUser) => Promise<void>
    handleRestore: (user: IUser) => Promise<void>
    closeModals: () => void
    confirmDelete: () => Promise<void>
    confirmResetPassword: (newPassword: string) => Promise<void>
    reload: () => void
    handleSearch: (query: string) => void
    handleSort: (sort: { key: string; order: 'asc' | 'desc' }) => void
    handlePageChange: (page: number) => void
    handleFilter: (filters: UsersFilterData) => void
    handleToggleFilter: () => void
    handleSelectOne: (id: string) => void
    handleDeleteSelected: () => Promise<void>
    handleClearSelection: () => void
}

export interface UsersTableSectionProps {
    users: IUser[]
    roles: IRole[]
    workspaces: IWorkspace[]
    total: number
    tableData: UsersTableData
    selectedUsers: string[]
    loading: boolean
    /** Identity writes (edit/delete/restore/reset/toggle-active) and bulk
     * selection are platform-admin only since Stage A — every one of those
     * endpoints 403s a non-platform caller. */
    isSuperAdmin: boolean
    currentUserId: string
    pendingUserIds: Set<string>
    onView: (user: IUser) => void
    onEdit: (user: IUser) => void
    onDelete: (user: IUser) => void
    onRestore: (user: IUser) => Promise<void>
    onResetPassword: (user: IUser) => void
    onToggleActive: (user: IUser) => Promise<void>
    onSort: (sort: { key: string; order: 'asc' | 'desc' }) => void
    onPageChange: (page: number) => void
    onSelectOne: (id: string) => void
}

export interface UsersActionToolsProps {
    isSuperAdmin: boolean
    onDownload?: () => void
}

export interface UsersTableToolsProps {
    tableData: UsersTableData
    onSearch: (query: string) => void
    onFilterOpen: () => void
}

export interface UsersFilterProps {
    open: boolean
    filterData: UsersFilterData
    roles: IRole[]
    workspaces: IWorkspace[]
    onClose: () => void
    onApply: (filters: UsersFilterData) => void
}

export interface UsersSelectedProps {
    selectedUsers: string[]
    onDelete: () => Promise<void>
    onClear: () => void
}

export interface DeleteUserModalProps {
    open: boolean
    user: IUser | null
    isSuperAdmin: boolean
    onClose: () => void
    onConfirm: () => Promise<void>
}

export interface ResetPasswordModalProps {
    open: boolean
    user: IUser | null
    onClose: () => void
    onConfirm: (newPassword: string) => Promise<void>
}
