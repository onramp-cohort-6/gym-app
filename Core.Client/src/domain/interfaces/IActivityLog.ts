export interface IActivityLog {
    id: string
    userId: string | null
    actorEmail: string | null
    actorDisplayName: string | null
    workspaceId: string | null
    entityType: string
    entityId: string
    action: string
    ipAddress: string | null
    userAgent: string | null
    metadata: string | null
    createdAt: string
}

export interface IPagedActivityLog {
    items: IActivityLog[]
    page: number
    pageSize: number
    totalCount: number
    totalPages: number
}
