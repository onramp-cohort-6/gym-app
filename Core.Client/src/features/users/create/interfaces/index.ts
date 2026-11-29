import type { WorkspaceRole } from '@/infrastructure/api/workspaceApi'
import type { IWorkspace } from '@/domain/interfaces/IWorkspace'
import type { UserCreateFormValues } from '@/features/users/form/UserCreateForm'

/** How the person is added: pick one (Multi mode, force-add holders), invite by email, or create directly. */
export type AddMethod = 'choice' | 'invite' | 'force'

export interface InviteFormValues {
    email: string
    workspaceId: string
    roleId: string
}

export interface UserCreateState {
    /** The step to show; null while the policy is still loading (nothing flashes). */
    method: AddMethod | null
    setMethod: (method: AddMethod) => void
    /** Multi mode and the caller may force add: the choice stays reachable ("Change method"). */
    canChangeMethod: boolean
    /** Inviting needs the email service; the policy says whether it is active. */
    canInviteByEmail: boolean
    isInviting: boolean
    onInviteSubmit: (values: InviteFormValues) => Promise<void>
    roles: WorkspaceRole[]
    workspaces: IWorkspace[]
    loading: boolean
    isSubmitting: boolean
    passwordRuleErrors: string[]
    /** Backend `Username.*` failure pinned under the Username field. */
    usernameError: string | null
    discardDialogOpen: boolean
    setDiscardDialogOpen: (open: boolean) => void
    onWorkspaceChange: (workspaceId: string) => void
    onFormSubmit: (values: UserCreateFormValues) => Promise<void>
    onConfirmDiscard: () => void
    onCancelDiscard: () => void
}

export interface MethodChoiceSectionProps {
    canInviteByEmail: boolean
    onChoose: (method: 'invite' | 'force') => void
}

export interface InviteUserSectionProps {
    workspaces: IWorkspace[]
    roles: WorkspaceRole[]
    canInviteByEmail: boolean
    isInviting: boolean
    onWorkspaceChange: (workspaceId: string) => void
    onSubmit: (values: InviteFormValues) => Promise<void>
}
