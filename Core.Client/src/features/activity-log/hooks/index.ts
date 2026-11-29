import { useCallback, useEffect, useState } from 'react'
import { apiGetActivity } from '@/infrastructure/api/activityApi'
import type { IActivityLog } from '@/domain/interfaces/IActivityLog'
import type { ActivityLogFilters, ActivityLogState } from '../interfaces'

const EMPTY_FILTERS: ActivityLogFilters = {
    userId: '',
    workspaceId: '',
    entityType: '',
    action: '',
    from: '',
    to: '',
}

export default function useActivityLogState(): ActivityLogState {
    const [logs, setLogs] = useState<IActivityLog[]>([])
    const [total, setTotal] = useState(0)
    const [loading, setLoading] = useState(false)

    const [tableData, setTableData] = useState({
        pageIndex: 1,
        pageSize: 20,
        sort: { key: '', order: 'asc' as 'asc' | 'desc' },
    })

    const [filters, setFilters] = useState<ActivityLogFilters>(EMPTY_FILTERS)
    const [filtersOpen, setFiltersOpen] = useState(false)

    const fetchLogs = useCallback(async () => {
        setLoading(true)
        try {
            const res = await apiGetActivity({
                userId: filters.userId || undefined,
                workspaceId: filters.workspaceId || undefined,
                entityType: filters.entityType || undefined,
                action: filters.action || undefined,
                from: filters.from || undefined,
                to: filters.to || undefined,
                page: tableData.pageIndex,
                pageSize: tableData.pageSize,
            })

            setLogs(res.data?.items ?? [])
            setTotal(res.data?.totalCount ?? 0)
        } finally {
            setLoading(false)
        }
    }, [filters, tableData.pageIndex, tableData.pageSize])

    useEffect(() => {
        fetchLogs()
    }, [fetchLogs])

    const handleSort = (sort: { key: string; order: 'asc' | 'desc' }) => {
        setTableData((prev) => ({ ...prev, sort }))
    }

    const handlePageChange = (page: number) => {
        setTableData((prev) => ({ ...prev, pageIndex: page }))
    }

    const handlePageSizeChange = (pageSize: number) => {
        setTableData((prev) => ({ ...prev, pageSize, pageIndex: 1 }))
    }

    const handleApplyFilters = (next: ActivityLogFilters) => {
        setFilters(next)
        setTableData((prev) => ({ ...prev, pageIndex: 1 }))
    }

    const handleClearFilters = () => {
        setFilters(EMPTY_FILTERS)
        setTableData((prev) => ({ ...prev, pageIndex: 1 }))
    }

    const handleToggleFilters = () => {
        setFiltersOpen((prev) => !prev)
    }

    return {
        logs,
        total,
        loading,
        tableData,
        filters,
        filtersOpen,
        handleSort,
        handlePageChange,
        handlePageSizeChange,
        handleApplyFilters,
        handleClearFilters,
        handleToggleFilters,
    }
}
