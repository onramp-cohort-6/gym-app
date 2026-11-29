import type { IUser } from '@/domain/interfaces/IUser'
import type {
    WorkspaceMembership,
    WorkspaceRole,
} from '@/infrastructure/api/workspaceApi'
import type { UserEditFormValues } from '@/features/users/form/UserForm'

export interface UserEditState {
    user: IUser | null
    roles: WorkspaceRole[]
    memberships: WorkspaceMembership[]
    loading: boolean
    isSubmitting: boolean
    /** Backend `Username.*` failure pinned under the Username field. */
    usernameError: string | null
    isChangingPassword: boolean
    deleteDialogOpen: boolean
    setDeleteDialogOpen: (open: boolean) => void
    getDefaultValues: () => Partial<UserEditFormValues>
    onWorkspaceChange: (workspaceId: string) => void
    onFormSubmit: (values: UserEditFormValues) => Promise<void>
    onConfirmDelete: () => Promise<void>
    onCancelDelete: () => void
    onChangePassword: (newPassword: string) => Promise<void>
}
