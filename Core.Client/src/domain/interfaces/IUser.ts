import type { IAddress } from './IAddress'
import type { Gender } from '../constants/gender.constant'

export interface IUser {
    id: string
    email: string
    gender?: Gender | null
    /**
     * @deprecated The backend replaced this single field with `firstName`/
     * `lastName` (confirmed via the Bruno collection's create/update-user
     * requests) — GET /users likely no longer populates it. Kept, rather than
     * removed, so the still-unmigrated edit/create forms and details page
     * keep compiling; prefer `firstName`/`lastName` for anything new.
     */
    displayName?: string | null
    firstName: string | null
    lastName: string | null
    roleId: string
    roleLevel: number
    /**
     * The user's platform-admin flag — the only legitimate "is this person a
     * platform admin" signal since Stage A (role levels are workspace-scoped
     * now and never reach 0).
     */
    isPlatformAdmin: boolean
    /** How many workspaces this user is an active member of. */
    workspaceCount: number
    workspaceId: string | null
    isActive: boolean
    isDeleted: boolean
    avatarUrl?: string | null
    username?: string | null
    phoneNumber?: string | null
    dateOfBirth?: string | null
    lastOnline?: number | null
    facebook?: string | null
    twitter?: string | null
    linkedIn?: string | null
    pinterest?: string | null
    addresses?: IAddress[]
}
