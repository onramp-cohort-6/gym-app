import type { IUser } from '@/domain/interfaces/IUser'
import type { IRole } from '@/domain/interfaces/IRole'
import type { IActivityLog } from '@/domain/interfaces/IActivityLog'

export interface UserDetailsState {
    user: IUser | null
    role: IRole | null
    /** Identity writes on this page are platform-admin only since Stage A. */
    isSuperAdmin: boolean
    activityLog: IActivityLog[]
    loading: boolean
    activityLoading: boolean
    deleteDialogOpen: boolean
    setDeleteDialogOpen: (open: boolean) => void
    onDelete: () => Promise<void>
    onToggleActive: () => Promise<void>
}

export interface UserProfileSectionProps {
    user: IUser
    role: IRole | null
    /** Gates every identity-write action on the card (edit, activate/
     * deactivate, delete). */
    isSuperAdmin: boolean
    onEditClick: () => void
    onDeleteClick: () => void
    onToggleActiveClick: () => void
}

export interface UserActivitySectionProps {
    activityLog: IActivityLog[]
    loading: boolean
}
