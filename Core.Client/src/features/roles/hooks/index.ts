import { createElement, useCallback, useEffect, useMemo, useState } from 'react'
import {
    apiGetRoles,
    apiCreateRole,
    apiUpdateRole,
    apiAssignRolePermissions,
    apiGetRolePermissions,
    apiDeleteRole,
} from '@/infrastructure/api/roleApi'
import { apiGetPermissions } from '@/infrastructure/api/permissionApi'
import { isFeatureAvailable } from '@/configs/features.config'
import toast from '@/kit/ui/toast'
import Notification from '@/kit/ui/Notification'
import type { IRole } from '@/domain/interfaces/IRole'
import type { IPermission } from '@/domain/interfaces/IPermission'
import type { RoleFormValues, RolesState } from '../interfaces'

export default function useRolesState(): RolesState {
    const [allRoles, setAllRoles] = useState<IRole[]>([])
    const [allPermissions, setAllPermissions] = useState<IPermission[]>([])
    const [currentPermissionNames, setCurrentPermissionNames] = useState<
        string[]
    >([])
    const [loading, setLoading] = useState(false)
    const [isSubmitting, setIsSubmitting] = useState(false)

    const [tableData, setTableData] = useState({
        pageIndex: 1,
        pageSize: 10,
        query: '',
        sort: { key: '', order: 'asc' as 'asc' | 'desc' },
    })

    const [isFormOpen, setFormOpen] = useState(false)
    const [isAssignOpen, setAssignOpen] = useState(false)
    const [isDeleteOpen, setDeleteOpen] = useState(false)
    const [selectedRole, setSelectedRole] = useState<IRole | null>(null)

    const load = useCallback(async () => {
        setLoading(true)
        try {
            const [rolesRes, permissionsRes] = await Promise.all([
                apiGetRoles(),
                apiGetPermissions(),
            ])
            setAllRoles(rolesRes.data ?? [])
            setAllPermissions(permissionsRes.data ?? [])
        } catch (err) {
            console.error('[Roles] load error:', err)
        } finally {
            setLoading(false)
        }
    }, [])

    useEffect(() => {
        void load()
    }, [load])

    const filtered = useMemo(() => {
        let result = [...allRoles]

        if (tableData.query) {
            const q = tableData.query.toLowerCase()
            result = result.filter(
                (r) =>
                    r.name.toLowerCase().includes(q) ||
                    (r.description?.toLowerCase().includes(q) ?? false),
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
    }, [allRoles, tableData.query, tableData.sort])

    const paginated = useMemo(() => {
        const start = (tableData.pageIndex - 1) * tableData.pageSize
        return filtered.slice(start, start + tableData.pageSize)
    }, [filtered, tableData.pageIndex, tableData.pageSize])

    const closeModals = () => {
        setFormOpen(false)
        setAssignOpen(false)
        setDeleteOpen(false)
        setSelectedRole(null)
        setCurrentPermissionNames([])
    }

    const openCreate = () => {
        setSelectedRole(null)
        setFormOpen(true)
    }

    const openEdit = (role: IRole) => {
        setSelectedRole(role)
        setFormOpen(true)
    }

    const openAssign = async (role: IRole) => {
        setSelectedRole(role)
        setAssignOpen(true)
        // GET /roles/{id}/permissions doesn't exist on the backend: no request while flagged.
        if (!isFeatureAvailable('roleCurrentPermissions')) {
            setCurrentPermissionNames([])
            return
        }
        setIsSubmitting(true)
        try {
            const res = await apiGetRolePermissions(role.id)
            setCurrentPermissionNames(res.data ?? [])
        } finally {
            setIsSubmitting(false)
        }
    }

    const openDelete = (role: IRole) => {
        setSelectedRole(role)
        setDeleteOpen(true)
    }

    const submitForm = async (values: RoleFormValues) => {
        setIsSubmitting(true)
        try {
            if (selectedRole) {
                await apiUpdateRole(selectedRole.id, {
                    name: values.name,
                    description: values.description || undefined,
                    level: values.level,
                    workspaceId:
                        typeof values.workspaceId === 'undefined'
                            ? undefined
                            : values.workspaceId,
                })
                toast.push(
                    createElement(Notification, {
                        title: 'Role updated',
                        type: 'success',
                    }),
                    { placement: 'top-center' },
                )
            } else {
                await apiCreateRole({
                    name: values.name,
                    description: values.description || undefined,
                    level: values.level,
                    workspaceId:
                        typeof values.workspaceId === 'undefined'
                            ? undefined
                            : values.workspaceId,
                    permissionNames: values.permissionNames,
                })
                toast.push(
                    createElement(Notification, {
                        title: 'Role created',
                        type: 'success',
                    }),
                    { placement: 'top-center' },
                )
            }

            closeModals()
            await load()
        } finally {
            setIsSubmitting(false)
        }
    }

    const submitAssign = async (permissionNames: string[]) => {
        if (!selectedRole) return
        setIsSubmitting(true)
        try {
            await apiAssignRolePermissions(selectedRole.id, { permissionNames })
            toast.push(
                createElement(Notification, {
                    title: 'Permissions assigned',
                    type: 'success',
                }),
                { placement: 'top-center' },
            )
            closeModals()
            await load()
        } finally {
            setIsSubmitting(false)
        }
    }

    const confirmDelete = async () => {
        if (!selectedRole) return
        setIsSubmitting(true)
        try {
            await apiDeleteRole(selectedRole.id)
            closeModals()
            await load()
            toast.push(
                createElement(Notification, {
                    title: 'Role deleted',
                    type: 'success',
                }),
                { placement: 'top-center' },
            )
        } finally {
            setIsSubmitting(false)
        }
    }

    const handleSearch = (query: string) =>
        setTableData((prev) => ({ ...prev, query, pageIndex: 1 }))

    const handleSort = (sort: { key: string; order: 'asc' | 'desc' }) =>
        setTableData((prev) => ({ ...prev, sort }))

    const handlePageChange = (page: number) =>
        setTableData((prev) => ({ ...prev, pageIndex: page }))

    return {
        roles: paginated,
        total: filtered.length,
        allPermissions,
        currentPermissionNames,
        loading,
        tableData,

        isFormOpen,
        isAssignOpen,
        isDeleteOpen,
        selectedRole,
        isSubmitting,

        openCreate,
        openEdit,
        openAssign,
        openDelete,
        closeModals,

        submitForm,
        submitAssign,
        confirmDelete,

        reload: load,
        handleSearch,
        handleSort,
        handlePageChange,
    }
}
