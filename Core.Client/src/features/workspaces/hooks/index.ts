import { useState, useEffect, useCallback, useMemo, createElement } from 'react'
import { useTranslation } from 'react-i18next'
import {
    apiGetWorkspacesPage,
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
    const [pageRows, setPageRows] = useState<IWorkspace[]>([])
    const [total, setTotal] = useState(0)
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

    // The server pages and searches (by name or display name) and orders by name; only the rows of the current page are
    // here, so a column sort below reorders that page and nothing else.
    const load = useCallback(async () => {
        setLoading(true)
        try {
            const res = await apiGetWorkspacesPage({
                page: tableData.pageIndex,
                pageSize: tableData.pageSize,
                search: tableData.query || undefined,
            })
            setPageRows(res.data.items)
            setTotal(res.data.totalCount)
        } catch {
            setPageRows([])
            setTotal(0)
        } finally {
            setLoading(false)
        }
    }, [tableData.pageIndex, tableData.pageSize, tableData.query])

    useEffect(() => {
        load()
    }, [load])

    const paginated = useMemo(() => {
        let result = [...pageRows]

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
    }, [pageRows, tableData.sort])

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
        total,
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
