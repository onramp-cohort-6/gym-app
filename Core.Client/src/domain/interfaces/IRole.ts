export interface IRole {
    id: string
    name: string
    description: string | null
    level: number
    workspaceId: string | null
}
