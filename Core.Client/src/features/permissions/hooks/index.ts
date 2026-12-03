import { useState, useEffect, useCallback, useMemo } from 'react'
import { apiGetPermissions } from '@/infrastructure/api/permissionApi'
import type { IPermission } from '@/domain/interfaces/IPermission'
import type { PermissionsState } from '../interfaces'

export default function usePermissionsState(): PermissionsState {
    const [allPermissions, setAllPermissions] = useState<IPermission[]>([])
    const [loading, setLoading] = useState(false)
    const [tableData, setTableData] = useState({
        pageIndex: 1,
        pageSize: 10,
        query: '',
        sort: { key: '', order: 'asc' as 'asc' | 'desc' },
    })

    const load = useCallback(() => {
        setLoading(true)
        apiGetPermissions()
            .then((res) => setAllPermissions(res.data ?? []))
            .finally(() => setLoading(false))
    }, [])

    useEffect(() => {
        load()
    }, [load])

    const filtered = useMemo(() => {
        let result = [...allPermissions]

        if (tableData.query) {
            const q = tableData.query.toLowerCase()
            result = result.filter(
                (p) =>
                    p.name.toLowerCase().includes(q) ||
                    (p.description?.toLowerCase().includes(q) ?? false),
            )
        }

        if (tableData.sort.key) {
            result = [...result].sort((a, b) => {
                const aVal = String(
                    (a as unknown as Record<string, unknown>)[
                        tableData.sort.key
                    ] ?? '',
                )
                const bVal = String(
                    (b as unknown as Record<string, unknown>)[
                        tableData.sort.key
                    ] ?? '',
                )
                return tableData.sort.order === 'asc'
                    ? aVal.localeCompare(bVal)
                    : bVal.localeCompare(aVal)
            })
        }

        return result
    }, [allPermissions, tableData.query, tableData.sort])

    const paginated = useMemo(() => {
        const start = (tableData.pageIndex - 1) * tableData.pageSize
        return filtered.slice(start, start + tableData.pageSize)
    }, [filtered, tableData.pageIndex, tableData.pageSize])

    const handleSearch = (query: string) =>
        setTableData((prev) => ({ ...prev, query, pageIndex: 1 }))

    const handleSort = (sort: { key: string; order: 'asc' | 'desc' }) =>
        setTableData((prev) => ({ ...prev, sort }))

    const handlePageChange = (page: number) =>
        setTableData((prev) => ({ ...prev, pageIndex: page }))

    const handlePageSizeChange = (pageSize: number) =>
        setTableData((prev) => ({ ...prev, pageSize, pageIndex: 1 }))

    return {
        permissions: paginated,
        total: filtered.length,
        loading,
        tableData,
        handleSearch,
        handleSort,
        handlePageChange,
        handlePageSizeChange,
    }
}
