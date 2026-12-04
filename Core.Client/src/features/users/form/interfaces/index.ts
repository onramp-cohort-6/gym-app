import type {
    WorkspaceMembership,
    WorkspaceRole,
} from '@/infrastructure/api/workspaceApi'
import type { IWorkspace } from '@/domain/interfaces/IWorkspace'

export interface BasicInfoSectionProps {
    email: string
    /** The backend's `Username.*` failure shown under the field (taken/invalid/reserved). */
    usernameError?: string | null
}

export interface CreateInfoSectionProps {
    passwordRuleErrors?: string[]
    /** The backend's `Username.*` failure shown under the field (taken/invalid/reserved). */
    usernameError?: string | null
}

export interface CreateRoleWorkspaceSectionProps {
    roles: WorkspaceRole[]
    workspaces: IWorkspace[]
    onWorkspaceChange: (workspaceId: string) => void
}

export interface RoleWorkspaceSectionProps {
    roles: WorkspaceRole[]
    memberships: WorkspaceMembership[]
    onWorkspaceChange: (workspaceId: string) => void
}
