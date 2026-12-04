import type {
    ApiKeyScope,
    ApiKeySummary,
    CreatedApiKey,
} from '@/infrastructure/api/apiKeyApi'

export interface ApiKeysProps {
    /** Workspace the drawer is showing; keys can only be managed for the session workspace. */
    workspaceId: string
    /** Only load while the surrounding drawer is open. */
    open: boolean
}

export interface ApiKeyExpiryOption {
    value: number | null
    label: string
}

export interface ApiKeysState {
    keys: ApiKeySummary[]
    isLoading: boolean
    // Paging (the server pages the key list)
    page: number
    pageSize: number
    totalCount: number
    onPageChange: (page: number) => void
    /** Key ids with a revoke in flight. */
    busyIds: Set<string>
    // Create dialog
    isCreateOpen: boolean
    name: string
    scopes: ApiKeyScope[]
    selectedScopes: string[]
    expiryDays: number | null
    isCreating: boolean
    /** The one-time reveal: the plaintext key, only until the dialog is closed. */
    created: CreatedApiKey | null
    onOpenCreate: () => void
    onCloseCreate: () => void
    onNameChange: (value: string) => void
    onToggleScope: (name: string, checked: boolean) => void
    onExpiryChange: (value: number | null) => void
    onCreate: () => Promise<void>
    onCopyKey: () => Promise<void>
    // Revoke confirmation
    revokeTarget: ApiKeySummary | null
    onAskRevoke: (key: ApiKeySummary) => void
    onCancelRevoke: () => void
    onConfirmRevoke: () => Promise<void>
}
