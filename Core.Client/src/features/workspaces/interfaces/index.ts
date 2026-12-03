import type { IWorkspace } from '@/domain/interfaces/IWorkspace'

export interface WorkspacesTableData {
    pageIndex: number
    pageSize: number
    query: string
    sort: { key: string; order: 'asc' | 'desc' }
}

export interface WorkspacesState {
    workspaces: IWorkspace[]
    allWorkspaces: IWorkspace[]
    total: number
    loading: boolean
    isFormOpen: boolean
    tableData: WorkspacesTableData
    // Super Admin "add an existing user to this workspace" — see AddMemberDialog
    // (reused as-is from the workspace switcher, which already takes plain
    // workspaceId/workspaceName props).
    managingMemberFor: { id: string; name: string } | null
    // Super Admin "click a workspace, see its members" — see WorkspaceMembersDrawer.
    viewingMembersFor: { id: string; name: string } | null
    // Platform admin: the organisation's feature switches (FeatureSwitchDrawer).
    featuresFor: { id: string; name: string } | null
    // Platform admin: the workspace awaiting suspend / reactivate confirmation.
    suspensionFor: {
        workspace: IWorkspace
        mode: 'suspend' | 'reactivate'
    } | null
    suspensionBusy: boolean
    openSuspend: (workspace: IWorkspace) => void
    openReactivate: (workspace: IWorkspace) => void
    closeSuspension: () => void
    confirmSuspension: (reason: string) => Promise<void>
    openFeatures: (workspace: IWorkspace) => void
    closeFeatures: () => void
    openCreate: () => void
    openManageMembers: (workspace: IWorkspace) => void
    closeManageMembers: () => void
    openViewMembers: (workspace: IWorkspace) => void
    closeViewMembers: () => void
    closeModals: () => void
    submitForm: (data: WorkspaceFormValues) => Promise<void>
    reload: () => void
    handleSearch: (query: string) => void
    handleSort: (sort: { key: string; order: 'asc' | 'desc' }) => void
    handlePageChange: (page: number) => void
}

export interface WorkspaceFormValues {
    name: string
}

export interface WorkspacesTableSectionProps {
    workspaces: IWorkspace[]
    total: number
    tableData: WorkspacesTableData
    loading: boolean
    onAdd: () => void
    onManageMembers: (workspace: IWorkspace) => void
    onViewMembers: (workspace: IWorkspace) => void
    onManageFeatures: (workspace: IWorkspace) => void
    onSuspend: (workspace: IWorkspace) => void
    onReactivate: (workspace: IWorkspace) => void
    onSort: (sort: { key: string; order: 'asc' | 'desc' }) => void
    onPageChange: (page: number) => void
}

export interface WorkspacesTableToolsProps {
    onSearch: (query: string) => void
}

export interface WorkspaceSuspensionDialogProps {
    workspace: IWorkspace | null
    mode: 'suspend' | 'reactivate'
    busy: boolean
    onClose: () => void
    onConfirm: (reason: string) => Promise<void>
}

export interface WorkspaceFormModalProps {
    open: boolean
    onClose: () => void
    onSubmit: (data: WorkspaceFormValues) => Promise<void>
}
