import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'
import endpointConfig from '@/configs/endpoint.config'
import { normalizeList } from './utils/normalizeList'
import type { IUser } from '@/domain/interfaces/IUser'
import type { IAddress } from '@/domain/interfaces/IAddress'

/**
 * GET /users wire shape — IUser with an optional `workspaceId` (normalized
 * to null by toUser()) and a `profilePicUrl` that IUser.avatarUrl ignores:
 * avatarUrl is fed by the avatar upload endpoints, not by user payloads —
 * declared for completeness and deliberately not surfaced (surfacing it
 * would change what the UI shows).
 */
interface UserWire extends Omit<IUser, 'workspaceId'> {
    workspaceId?: string | null
    profilePicUrl?: string | null
}

function toUser(wire: UserWire): IUser {
    const { workspaceId, ...rest } = wire
    return {
        ...rest,
        isPlatformAdmin: wire.isPlatformAdmin,
        workspaceCount: wire.workspaceCount,
        workspaceId: workspaceId ?? null,
    }
}

export interface CreateUserInput {
    email: string
    password: string
    displayName?: string
    /** Optional — follows the shared username rules (see `usernameRules.ts`). */
    username?: string
    roleId: string
    workspaceId?: string | null
    avatarUrl?: string
}

export interface UpdateUserInput {
    displayName?: string
    roleId?: string
    workspaceId?: string | null
    avatarUrl?: string
    isActive?: boolean
    username?: string | null
    phoneNumber?: string | null
    dateOfBirth?: string | null
    facebook?: string | null
    twitter?: string | null
    linkedIn?: string | null
    pinterest?: string | null
    addresses?: IAddress[]
}

export async function apiToggleUserActive(userId: string, isActive: boolean) {
    const raw = await apiClient.put<void>(endpointConfig.userById(userId), {
        isActive,
    })
    return handleResponse<ApiResponse<void>>(raw)
}

export interface ResetUserPasswordDto {
    newPassword: string
}

export async function apiGetUserById(userId: string) {
    const raw = await apiClient.get<UserWire>(endpointConfig.userById(userId))
    const result = handleResponse<ApiResponse<UserWire>>(raw)
    return { ...result, data: result.data ? toUser(result.data) : result.data }
}

export async function apiGetUsers(workspaceId?: string) {
    const qs = workspaceId ? `?workspaceId=${workspaceId}` : ''
    const raw = await apiClient.get<UserWire[]>(`${endpointConfig.users}${qs}`)
    const result = handleResponse<ApiResponse<UserWire[]>>(raw)
    return { ...result, data: normalizeList(result.data).map(toUser) }
}

export async function apiCreateUser(data: CreateUserInput) {
    const raw = await apiClient.post<string>(endpointConfig.users, data)
    return handleResponse<ApiResponse<string>>(raw)
}

export async function apiUpdateUser(userId: string, data: UpdateUserInput) {
    const raw = await apiClient.put<void>(endpointConfig.userById(userId), data)
    return handleResponse<ApiResponse<void>>(raw)
}

export async function apiDeleteUser(userId: string) {
    const raw = await apiClient.del<void>(endpointConfig.userById(userId))
    return handleResponse<ApiResponse<void>>(raw)
}

/** Most ids the server accepts in one bulk delete. */
export const BULK_DELETE_MAX_USERS = 100

/** One id's outcome of a bulk delete; `errorCode`/`message` are set only when `success` is false. */
export interface BulkDeleteUserResult {
    userId: string
    success: boolean
    errorCode: string | null
    message: string | null
}

export interface BulkDeleteUsersResult {
    requested: number
    deleted: number
    failed: number
    results: BulkDeleteUserResult[]
}

/**
 * `POST /users/bulk-delete` — the single delete's permission and rules applied to up to 100 ids in one request, with
 * one result per id (a refusal for one id never blocks the others).
 */
export async function apiBulkDeleteUsers(userIds: string[]) {
    const raw = await apiClient.post<BulkDeleteUsersResult>(
        endpointConfig.usersBulkDelete,
        { userIds },
    )
    return handleResponse<ApiResponse<BulkDeleteUsersResult>>(raw)
}

/**
 * Same `users.delete` permission as apiDeleteUser — restore is delete's inverse.
 * Sends `{}` rather than no body — this backend's command binding rejects a
 * truly empty POST body (confirmed on /auth/refresh and /auth/logout).
 */
export async function apiRestoreUser(userId: string) {
    const raw = await apiClient.post<void>(
        endpointConfig.userRestore(userId),
        {},
    )
    return handleResponse<ApiResponse<void>>(raw)
}

export async function apiResetUserPassword(
    userId: string,
    data: ResetUserPasswordDto,
) {
    const raw = await apiClient.post<void>(
        endpointConfig.userResetPassword(userId),
        data,
    )
    return handleResponse<ApiResponse<void>>(raw)
}

export async function apiUploadUserAvatar(userId: string, file: File) {
    const form = new FormData()
    form.append('file', file)
    const raw = await apiClient.sendFormData<string>(
        'POST',
        endpointConfig.userAvatar(userId),
        form,
    )
    return handleResponse<ApiResponse<string>>(raw)
}

export async function apiUploadMyAvatar(file: File) {
    const form = new FormData()
    form.append('file', file)
    const raw = await apiClient.sendFormData<string>(
        'POST',
        endpointConfig.myAvatar,
        form,
    )
    return handleResponse<ApiResponse<string>>(raw)
}

export async function apiDeleteMyAvatar() {
    const raw = await apiClient.del<void>(endpointConfig.myAvatar)
    return handleResponse<ApiResponse<void>>(raw)
}

export interface ChangeEmailDto {
    newEmail: string
    password: string
}

/** PUT /users/me/email (UserCredentialsController.cs) — distinct from PUT /account/security (password). */
export async function apiChangeEmail(data: ChangeEmailDto) {
    const raw = await apiClient.put<void>(endpointConfig.myEmail, data)
    return handleResponse<ApiResponse<void>>(raw)
}
