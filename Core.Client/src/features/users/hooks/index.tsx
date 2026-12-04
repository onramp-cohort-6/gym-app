import { useState, useEffect, useCallback, useMemo } from 'react'
import {
    BULK_DELETE_MAX_USERS,
    apiBulkDeleteUsers,
    apiGetUsers,
    apiDeleteUser,
    apiRestoreUser,
    apiResetUserPassword,
    apiToggleUserActive,
} from '@/infrastructure/api/userApi'
import { apiGetRoles } from '@/infrastructure/api/roleApi'
import { apiGetWorkspaces } from '@/infrastructure/api/workspaceApi'
import { useAuth } from '@/auth'
import { ApiError } from '@/core'
import toast from '@/kit/ui/toast'
import Notification from '@/kit/ui/Notification'
import type { IUser } from '@/domain/interfaces/IUser'
import type { IRole } from '@/domain/interfaces/IRole'
import type { IWorkspace } from '@/domain/interfaces/IWorkspace'
import type { UsersState, UsersFilterData } from '../interfaces'

function showErrorToast(error: unknown, fallback: string) {
    const message = error instanceof ApiError ? error.message : fallback
    toast.push(<Notification title={message} type="danger" />, {
        placement: 'top-center',
    })
}

export default function useUsersState(): UsersState {
    const { user } = useAuth()
    // The backend already returns deleted users in the list payload — only
    // super_admin should actually see them, everyone else keeps the
    // previous filtered-out behavior. Every identity write (edit, delete,
    // restore, reset password, toggle active) is platform-admin only since
    // Stage A, so this one flag gates all of them.
    const isSuperAdmin = user.authority?.includes('super_admin') ?? false
    const currentUserId = user.userId ?? ''

    const [allUsers, setAllUsers] = useState<IUser[]>([])
    const [roles, setRoles] = useState<IRole[]>([])
    const [workspaces, setWorkspaces] = useState<IWorkspace[]>([])
    const [loading, setLoading] = useState(false)
    const [selectedUser, setSelectedUser] = useState<IUser | null>(null)
    const [isDeleteOpen, setDeleteOpen] = useState(false)
    const [isResetPasswordOpen, setResetPasswordOpen] = useState(false)
    const [tableData, setTableData] = useState({
        pageIndex: 1,
        pageSize: 10,
        query: '',
        sort: { key: '', order: 'asc' as 'asc' | 'desc' },
    })
    const [filterData, setFilterData] = useState<UsersFilterData>({
        status: [],
        workspaceId: [],
        roleId: [],
    })
    const [filterOpen, setFilterOpen] = useState(false)
    const [selectedUsers, setSelectedUsers] = useState<string[]>([])
    // Restore and toggle-active fire straight from the row button with no
    // confirm modal to hold its own submitting state, so the row itself has
    // to track "this user's action is in flight" for the button to show it.
    const [pendingUserIds, setPendingUserIds] = useState<Set<string>>(new Set())

    const withPendingUser = async (
        userId: string,
        action: () => Promise<void>,
    ) => {
        setPendingUserIds((prev) => new Set(prev).add(userId))
        try {
            await action()
        } finally {
            setPendingUserIds((prev) => {
                const next = new Set(prev)
                next.delete(userId)
                return next
            })
        }
    }

    const load = useCallback(async () => {
        setLoading(true)
        try {
            const [usersRes, rolesRes, workspacesRes] = await Promise.all([
                apiGetUsers(),
                apiGetRoles(),
                apiGetWorkspaces(),
            ])
            setAllUsers(usersRes.data ?? [])
            setRoles(rolesRes.data ?? [])
            setWorkspaces(workspacesRes.data ?? [])
        } finally {
            setLoading(false)
        }
    }, [])

    useEffect(() => {
        load()
    }, [load])

    const filtered = useMemo(() => {
        let result = isSuperAdmin
            ? allUsers
            : allUsers.filter((u) => !u.isDeleted)

        if (filterData.status.length) {
            result = result.filter((u) =>
                filterData.status.includes(u.isActive ? 'active' : 'inactive'),
            )
        }

        if (filterData.workspaceId.length) {
            result = result.filter((u) =>
                u.workspaceId
                    ? filterData.workspaceId.includes(u.workspaceId)
                    : false,
            )
        }

        if (filterData.roleId.length) {
            result = result.filter((u) => filterData.roleId.includes(u.roleId))
        }

        if (tableData.query) {
            const q = tableData.query.toLowerCase()
            result = result.filter(
                (u) =>
                    u.email.toLowerCase().includes(q) ||
                    (u.firstName?.toLowerCase().includes(q) ?? false) ||
                    (u.lastName?.toLowerCase().includes(q) ?? false),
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
    }, [allUsers, filterData, tableData.query, tableData.sort, isSuperAdmin])

    const paginated = useMemo(() => {
        const start = (tableData.pageIndex - 1) * tableData.pageSize
        return filtered.slice(start, start + tableData.pageSize)
    }, [filtered, tableData.pageIndex, tableData.pageSize])

    const closeModals = () => {
        setDeleteOpen(false)
        setResetPasswordOpen(false)
        setSelectedUser(null)
    }

    const confirmDelete = async () => {
        if (!selectedUser) return
        try {
            await apiDeleteUser(selectedUser.id)
            closeModals()
            load()
        } catch (error) {
            showErrorToast(error, 'Unable to delete user')
        }
    }

    const handleRestore = (targetUser: IUser) =>
        withPendingUser(targetUser.id, async () => {
            try {
                await apiRestoreUser(targetUser.id)
                toast.push(
                    <Notification title="User restored" type="success" />,
                    {
                        placement: 'top-center',
                    },
                )
                await load()
            } catch (error) {
                showErrorToast(error, 'Unable to restore user')
            }
        })

    const confirmResetPassword = async (newPassword: string) => {
        if (!selectedUser) return
        await apiResetUserPassword(selectedUser.id, { newPassword })
        closeModals()
    }

    const handleSearch = (query: string) =>
        setTableData((prev) => ({ ...prev, query, pageIndex: 1 }))

    const handleSort = (sort: { key: string; order: 'asc' | 'desc' }) =>
        setTableData((prev) => ({ ...prev, sort }))

    const handlePageChange = (page: number) =>
        setTableData((prev) => ({ ...prev, pageIndex: page }))

    const handleFilter = (filters: UsersFilterData) => {
        setFilterData(filters)
        setFilterOpen(false)
        setTableData((prev) => ({ ...prev, pageIndex: 1 }))
    }

    const handleToggleFilter = () => setFilterOpen((prev) => !prev)

    const handleSelectOne = (id: string) =>
        setSelectedUsers((prev) =>
            prev.includes(id) ? prev.filter((s) => s !== id) : [...prev, id],
        )

    // One bulk request per 100 selected users (the server's limit) instead of one request per user. Each id is judged
    // on its own server-side, so refused users stay selected and are reported together.
    const handleDeleteSelected = async () => {
        try {
            const failures: { userId: string; message: string }[] = []
            let deleted = 0
            for (
                let start = 0;
                start < selectedUsers.length;
                start += BULK_DELETE_MAX_USERS
            ) {
                const res = await apiBulkDeleteUsers(
                    selectedUsers.slice(start, start + BULK_DELETE_MAX_USERS),
                )
                deleted += res.data?.deleted ?? 0
                for (const r of res.data?.results ?? []) {
                    if (!r.success)
                        failures.push({
                            userId: r.userId,
                            message: r.message ?? 'Unable to delete',
                        })
                }
            }
            setSelectedUsers(failures.map((f) => f.userId))
            if (deleted > 0) {
                toast.push(
                    <Notification
                        title={
                            deleted === 1
                                ? '1 user deleted'
                                : `${deleted} users deleted`
                        }
                        type="success"
                    />,
                    { placement: 'top-center' },
                )
            }
            if (failures.length > 0) {
                toast.push(
                    <Notification
                        title={`${failures.length} could not be deleted`}
                        type="danger"
                    >
                        {failures[0].message}
                    </Notification>,
                    { placement: 'top-center' },
                )
            }
            await load()
        } catch (error) {
            showErrorToast(error, 'Unable to delete selected users')
        }
    }

    const handleClearSelection = () => setSelectedUsers([])

    const handleToggleActive = (targetUser: IUser) =>
        withPendingUser(targetUser.id, async () => {
            try {
                await apiToggleUserActive(targetUser.id, !targetUser.isActive)
                toast.push(
                    <Notification
                        title={
                            targetUser.isActive
                                ? 'User deactivated'
                                : 'User activated'
                        }
                        type="success"
                    />,
                    { placement: 'top-center' },
                )
                await load()
            } catch (error) {
                showErrorToast(error, 'Unable to update user status')
            }
        })

    return {
        users: paginated,
        total: filtered.length,
        roles,
        workspaces,
        loading,
        selectedUser,
        isDeleteOpen,
        isResetPasswordOpen,
        tableData,
        filterData,
        filterOpen,
        selectedUsers,
        isSuperAdmin,
        currentUserId,
        pendingUserIds,
        openDelete: (u) => {
            setSelectedUser(u)
            setDeleteOpen(true)
        },
        openResetPassword: (u) => {
            setSelectedUser(u)
            setResetPasswordOpen(true)
        },
        handleToggleActive,
        handleRestore,
        closeModals,
        confirmDelete,
        confirmResetPassword,
        reload: load,
        handleSearch,
        handleSort,
        handlePageChange,
        handleFilter,
        handleToggleFilter,
        handleSelectOne,
        handleDeleteSelected,
        handleClearSelection,
    }
}
