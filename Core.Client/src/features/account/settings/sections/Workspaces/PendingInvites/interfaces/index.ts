import type { WorkspaceInviteSummary } from '@/infrastructure/api/workspaceApi'

export interface PendingInvitesProps {
    /** Workspace whose open invites are listed. */
    workspaceId: string
    /** Only load while the surrounding drawer is open. */
    open: boolean
    /** Bump to reload, e.g. after a new invite was sent from the add-member dialog. */
    refreshKey: number
}

export interface PendingInvitesState {
    invites: WorkspaceInviteSummary[]
    isLoading: boolean
    // Paging (the server pages the open invites)
    page: number
    pageSize: number
    totalCount: number
    onPageChange: (page: number) => void
    /** Invite ids with a resend or revoke in flight. */
    busyIds: Set<string>
    /** The invite the admin is being asked to confirm revoking, if any. */
    revokeTarget: WorkspaceInviteSummary | null
    onResend: (invite: WorkspaceInviteSummary) => Promise<void>
    onAskRevoke: (invite: WorkspaceInviteSummary) => void
    onCancelRevoke: () => void
    onConfirmRevoke: () => Promise<void>
}
