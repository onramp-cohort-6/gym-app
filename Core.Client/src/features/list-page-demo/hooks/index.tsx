import { useMemo } from 'react'
import useListPage from '@/components/ListPage/hooks/useListPage'
import { isFeatureAvailable } from '@/configs/features.config'
import {
    apiCreateRole,
    apiDeleteRole,
    apiGetRolesPage,
    apiUpdateRole,
} from '@/infrastructure/api/roleApi'
import type { ColumnDef } from '@tanstack/react-table'
import type { IRole } from '@/domain/interfaces/IRole'
import type {
    ListPageDemoState,
    RoleDemoFilters,
    RoleDemoValues,
} from '../interfaces'

const LEVELS: Record<number, string> = {
    0: 'SuperAdmin',
    1: 'Admin',
}

const levelLabel = (level: number) => LEVELS[level] ?? 'User'

const LABELS = {
    add: 'Add role',
    createTitle: 'Create role',
    editTitle: 'Edit role',
    removeTitle: 'Delete role',
    searchPlaceholder: 'Search roles...',
    created: 'Role created',
    updated: 'Role updated',
    removed: 'Role deleted',
    saveFailed: 'Could not save the role.',
    removeFailed: 'Could not delete the role.',
}

const INITIAL_FILTERS: RoleDemoFilters = { level: '' }

/**
 * The roles list built with the shared list-page pattern. The level filter has no server parameter, so this
 * page reads the (small) set of roles and filters it itself; a resource whose endpoint takes the filter just
 * forwards `filters` to it instead.
 */
export default function useListPageDemo(): ListPageDemoState {
    const state = useListPage<IRole, RoleDemoValues, RoleDemoFilters>({
        getId: (role) => role.id,
        getName: (role) => role.name,
        initialFilters: INITIAL_FILTERS,
        labels: LABELS,
        fetchPage: async ({ page = 1, pageSize = 20, search, filters }) => {
            if (!filters.level) {
                return (await apiGetRolesPage({ page, pageSize, search })).data
            }
            const all = await apiGetRolesPage({
                page: 1,
                pageSize: 100,
                search,
            })
            const matching = all.data.items.filter(
                (role) => String(role.level) === filters.level,
            )
            const start = (page - 1) * pageSize
            return {
                items: matching.slice(start, start + pageSize),
                page,
                pageSize,
                totalCount: matching.length,
                totalPages: Math.ceil(matching.length / pageSize),
            }
        },
        create: (values) =>
            apiCreateRole({
                name: values.name,
                description: values.description || undefined,
                level: values.level,
                permissionNames: [],
            }),
        update: (role, values) =>
            apiUpdateRole(role.id, {
                name: values.name,
                description: values.description || undefined,
                level: values.level,
                workspaceId: role.workspaceId,
            }),
        // DELETE /roles/{id} is not on the backend yet: the Delete action stays hidden while it is flagged.
        remove: isFeatureAvailable('roleDelete')
            ? (role) => apiDeleteRole(role.id)
            : undefined,
    })

    const columns: ColumnDef<IRole>[] = useMemo(
        () => [
            {
                id: 'name',
                header: 'Name',
                cell: ({ row }) => (
                    <span className="font-medium text-sm">
                        {row.original.name}
                    </span>
                ),
            },
            {
                id: 'description',
                header: 'Description',
                cell: ({ row }) => (
                    <span className="text-sm text-gray-500">
                        {row.original.description ?? '—'}
                    </span>
                ),
            },
            {
                id: 'level',
                header: 'Level',
                cell: ({ row }) => (
                    <span className="text-sm">
                        {levelLabel(row.original.level)}
                    </span>
                ),
            },
        ],
        [],
    )

    const levelOptions = useMemo(
        () => [
            { value: '', label: 'All levels' },
            { value: '0', label: 'SuperAdmin' },
            { value: '1', label: 'Admin' },
            { value: '2', label: 'User' },
        ],
        [],
    )

    return { state, columns, levelOptions }
}
