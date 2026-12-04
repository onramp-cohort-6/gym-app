import endpointConfig from '@/configs/endpoint.config'
import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'

/** One linked external sign-in identity (`GET /account/external-logins`). */
export interface IExternalLogin {
    provider: string
    /** The provider's email at link time (display only). */
    email: string | null
    linkedAt: string
}

export interface IExternalLoginsResponse {
    /** False for an account created by Google that never chose a password. */
    hasPassword: boolean
    /** Whether unlinking would still leave the person a way to sign in. */
    canUnlink: boolean
    logins: IExternalLogin[]
}

export async function apiGetExternalLogins() {
    const raw = await apiClient.get<IExternalLoginsResponse>(
        endpointConfig.accountExternalLogins,
    )
    return handleResponse<ApiResponse<IExternalLoginsResponse>>(raw)
}

/**
 * `nonce` is the one the page gave Google Identity Services for this token. `currentPassword` is needed only when
 * the Google account's email differs from the account's.
 */
export async function apiLinkGoogleAccount(
    idToken: string,
    nonce: string,
    currentPassword?: string,
) {
    const raw = await apiClient.post<IExternalLogin>(
        endpointConfig.accountExternalLoginsGoogle,
        { idToken, nonce, currentPassword },
    )
    return handleResponse<ApiResponse<IExternalLogin>>(raw)
}

export async function apiUnlinkExternalLogin(provider: string) {
    const raw = await apiClient.del<void>(
        endpointConfig.accountExternalLoginByProvider(provider),
    )
    return handleResponse<ApiResponse<void>>(raw)
}
