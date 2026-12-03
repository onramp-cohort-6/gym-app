import { useState, useEffect, useCallback, useMemo, createElement } from 'react'
import { useTranslation } from 'react-i18next'
import {
    apiGetWorkspaces,
    apiCreateWorkspace,
    apiSuspendWorkspace,
    apiReactivateWorkspace,
} from '@/infrastructure/api/workspaceApi'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import { emitWorkspaceSessionEvent } from '@/infrastructure/http/client/ApiClient'
import toast from '@/kit/ui/toast'
import Notification from '@/kit/ui/Notification'
import type { IWorkspace } from '@/domain/interfaces/IWorkspace'
import type { WorkspacesState, WorkspaceFormValues } from '../interfaces'

/**
 * Super Admin's "all workspaces" console — a flat list (the parent/branch
 * hierarchy is gone; every workspace is standalone). Lets a platform admin
 * create a workspace and add an existing user to any workspace
 * (`managingMemberFor` → `AddMemberDialog`, reused as-is from the workspace
 * switcher).
 */
export default function useWorkspacesState(): WorkspacesState {
    const { t } = useTranslation()
    const [allWorkspaces, setAllWorkspaces] = useState<IWorkspace[]>([])
    const [loading, setLoading] = useState(false)
    const [isFormOpen, setFormOpen] = useState(false)
    const [managingMemberFor, setManagingMemberFor] = useState<{
        id: string
        name: string
    } | null>(null)
    const [viewingMembersFor, setViewingMembersFor] = useState<{
        id: string
        name: string
    } | null>(null)
    const [featuresFor, setFeaturesFor] = useState<{
        id: string
        name: string
    } | null>(null)
    const [suspensionFor, setSuspensionFor] = useState<{
        workspace: IWorkspace
        mode: 'suspend' | 'reactivate'
    } | null>(null)
    const [suspensionBusy, setSuspensionBusy] = useState(false)
    const [tableData, setTableData] = useState({
        pageIndex: 1,
        pageSize: 10,
        query: '',
        sort: { key: '', order: 'asc' as 'asc' | 'desc' },
    })

    const load = useCallback(async () => {
        setLoading(true)
        try {
            const res = await apiGetWorkspaces()
            setAllWorkspaces(res.data ?? [])
        } finally {
            setLoading(false)
        }
    }, [])

    useEffect(() => {
        load()
    }, [load])

    const filtered = useMemo(() => {
        let result = [...allWorkspaces]

        if (tableData.query) {
            const q = tableData.query.toLowerCase()
            result = result.filter((t) => t.name.toLowerCase().includes(q))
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
    }, [allWorkspaces, tableData.query, tableData.sort])

    const paginated = useMemo(() => {
        const start = (tableData.pageIndex - 1) * tableData.pageSize
        return filtered.slice(start, start + tableData.pageSize)
    }, [filtered, tableData.pageIndex, tableData.pageSize])

    const closeModals = () => {
        setFormOpen(false)
    }

    const submitForm = async (data: WorkspaceFormValues) => {
        // POST /workspaces — the caller becomes the new workspace's Admin
        // member, so the workspace switcher's membership list is stale the
        // moment this resolves.
        await apiCreateWorkspace(data.name)
        closeModals()
        toast.push(
            createElement(Notification, {
                title: "Workspace created — you're its admin",
                type: 'success',
            }),
            { placement: 'top-center' },
        )
        load()
        emitWorkspaceSessionEvent({ type: 'workspace-memberships-changed' })
    }

    const confirmSuspension = async (reason: string) => {
        if (!suspensionFor) return
        const { workspace, mode } = suspensionFor
        setSuspensionBusy(true)
        try {
            if (mode === 'suspend') {
                await apiSuspendWorkspace(workspace.id, reason)
            } else {
                await apiReactivateWorkspace(workspace.id)
            }
            setSuspensionFor(null)
            toast.push(
                createElement(Notification, {
                    title: t(
                        mode === 'suspend'
                            ? 'workspaceSuspension.suspended'
                            : 'workspaceSuspension.reactivated',
                    ),
                    type: 'success',
                }),
                { placement: 'top-center' },
            )
            await load()
        } catch (err) {
            showApiErrorToast(err, t('workspaceSuspension.failed'))
        } finally {
            setSuspensionBusy(false)
        }
    }

    const handleSearch = (query: string) =>
        setTableData((prev) => ({ ...prev, query, pageIndex: 1 }))

    const handleSort = (sort: { key: string; order: 'asc' | 'desc' }) =>
        setTableData((prev) => ({ ...prev, sort }))

    const handlePageChange = (page: number) =>
        setTableData((prev) => ({ ...prev, pageIndex: page }))

    return {
        workspaces: paginated,
        allWorkspaces,
        total: filtered.length,
        loading,
        isFormOpen,
        tableData,
        managingMemberFor,
        viewingMembersFor,
        featuresFor,
        suspensionFor,
        suspensionBusy,
        openSuspend: (workspace) =>
            setSuspensionFor({ workspace, mode: 'suspend' }),
        openReactivate: (workspace) =>
            setSuspensionFor({ workspace, mode: 'reactivate' }),
        closeSuspension: () => setSuspensionFor(null),
        confirmSuspension,
        openFeatures: (workspace) =>
            setFeaturesFor({ id: workspace.id, name: workspace.name }),
        closeFeatures: () => setFeaturesFor(null),
        openViewMembers: (workspace) =>
            setViewingMembersFor({ id: workspace.id, name: workspace.name }),
        closeViewMembers: () => setViewingMembersFor(null),
        openCreate: () => setFormOpen(true),
        openManageMembers: (workspace) =>
            setManagingMemberFor({ id: workspace.id, name: workspace.name }),
        closeManageMembers: () => setManagingMemberFor(null),
        closeModals,
        submitForm,
        reload: load,
        handleSearch,
        handleSort,
        handlePageChange,
    }
}
