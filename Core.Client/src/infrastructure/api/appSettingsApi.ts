import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'
import endpointConfig from '@/configs/endpoint.config'
import type { IAppSettings } from '@/domain/interfaces/IAppSettings'

/** Public, no auth needed — safe to call before any sign-in attempt. */
export async function apiGetAppSettings() {
    const raw = await apiClient.get<IAppSettings>(endpointConfig.appSettings)
    return handleResponse<ApiResponse<IAppSettings>>(raw)
}

/**
 * Platform admin only. `forceEmailVerificationAtSignIn` omitted = unchanged; the other two are
 * required by the backend command, so callers pass the current values back.
 */
export async function apiUpdateAppSettings(body: {
    requireEmailVerification: boolean
    mfaFeatureEnabled: boolean
    forceEmailVerificationAtSignIn?: boolean
}) {
    const raw = await apiClient.put<IAppSettings>(
        endpointConfig.appSettings,
        body,
    )
    return handleResponse<ApiResponse<IAppSettings>>(raw)
}
