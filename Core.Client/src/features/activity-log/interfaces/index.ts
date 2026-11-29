import type { IActivityLog } from '@/domain/interfaces/IActivityLog'

export interface ActivityLogFilters {
    userId: string
    workspaceId: string
    entityType: string
    action: string
    from: string
    to: string
}

export interface ActivityLogTableData {
    pageIndex: number
    pageSize: number
    sort: { key: string; order: 'asc' | 'desc' }
}

export interface ActivityLogState {
    logs: IActivityLog[]
    total: number
    loading: boolean
    tableData: ActivityLogTableData
    filters: ActivityLogFilters
    filtersOpen: boolean
    handleSort: (sort: { key: string; order: 'asc' | 'desc' }) => void
    handlePageChange: (page: number) => void
    handlePageSizeChange: (pageSize: number) => void
    handleApplyFilters: (filters: ActivityLogFilters) => void
    handleClearFilters: () => void
    handleToggleFilters: () => void
}

export interface ActivityFiltersSectionProps {
    filtersOpen: boolean
    filters: ActivityLogFilters
    onApply: (filters: ActivityLogFilters) => void
    onClear: () => void
    onToggle: () => void
}

export interface ActivityTableSectionProps {
    logs: IActivityLog[]
    total: number
    loading: boolean
    tableData: ActivityLogTableData
    onSort: (sort: { key: string; order: 'asc' | 'desc' }) => void
    onPageChange: (page: number) => void
    onPageSizeChange: (pageSize: number) => void
}
