import type { WorkspaceInvitePreview } from '@/infrastructure/api/workspaceApi'

export interface AcceptInviteState {
    preview: WorkspaceInvitePreview | null
    loadError: string | null
    isLoading: boolean
    firstName: string
    lastName: string
    password: string
    /** One entry per broken password rule (422), shown as a list under the field. */
    passwordRuleErrors: string[]
    isSubmitting: boolean
    isAccepted: boolean
    setFirstName: (value: string) => void
    setLastName: (value: string) => void
    setPassword: (value: string) => void
    handleSubmit: () => Promise<void>
}
