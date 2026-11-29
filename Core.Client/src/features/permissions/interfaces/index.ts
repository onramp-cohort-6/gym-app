import type { IPermission } from '@/domain/interfaces/IPermission'

export interface PermissionsTableData {
    pageIndex: number
    pageSize: number
    query: string
    sort: { key: string; order: 'asc' | 'desc' }
}

export interface PermissionsState {
    permissions: IPermission[]
    total: number
    loading: boolean
    tableData: PermissionsTableData
    handleSearch: (query: string) => void
    handleSort: (sort: { key: string; order: 'asc' | 'desc' }) => void
    handlePageChange: (page: number) => void
    handlePageSizeChange: (pageSize: number) => void
}

export interface AllPermissionsSectionProps {
    permissions: IPermission[]
    total: number
    tableData: PermissionsTableData
    loading: boolean
    onSearch: (query: string) => void
    onSort: (sort: { key: string; order: 'asc' | 'desc' }) => void
    onPageChange: (page: number) => void
    onPageSizeChange: (pageSize: number) => void
}

export interface MyPermissionsSectionProps {
    myPermissions: string[]
    loading: boolean
}
