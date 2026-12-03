export interface IWorkspaceAdminSummary {
    userId: string
    email: string
    firstName: string | null
    lastName: string | null
}

export interface IWorkspace {
    id: string
    name: string
    /** False when the workspace was deactivated by the user-deactivation cascade. */
    isActive: boolean
    /** True when a platform admin suspended it directly (separate from isActive). */
    isSuspended: boolean
    suspendedAt: string | null
    suspensionReason: string | null
    admins: IWorkspaceAdminSummary[]
}
