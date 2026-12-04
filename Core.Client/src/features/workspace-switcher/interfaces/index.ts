import type { WorkspaceMembership } from '@/infrastructure/api/workspaceApi'

export interface WorkspaceSwitcherState {
    workspaces: WorkspaceMembership[]
    /** The session workspace's membership, or null until the list has loaded. */
    current: WorkspaceMembership | null
    addMemberOpen: boolean
    setAddMemberOpen: (open: boolean) => void
    /** Show the list of organisations to switch between. */
    canSwitch: boolean
    /** Show "Add or invite" for the current organisation. */
    canInvite: boolean
    /** Show "Create new workspace". */
    canCreate: boolean
    loadWorkspaces: () => void
    handleSwitch: (workspaceId: string) => Promise<void>
}
