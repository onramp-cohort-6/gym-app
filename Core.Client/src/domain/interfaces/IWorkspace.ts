export interface IWorkspaceAdminSummary {
    userId: string
    email: string
    firstName: string | null
    lastName: string | null
}

export interface IWorkspace {
    id: string
    name: string
    isActive: boolean
    admins: IWorkspaceAdminSummary[]
}
