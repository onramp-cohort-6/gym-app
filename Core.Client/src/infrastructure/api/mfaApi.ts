import endpointConfig from '@/configs/endpoint.config'
import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'
import type { MfaChannelValue } from '@/domain/constants/mfaChannel.constant'

// ── Login-time MFA challenge (pre-auth) ─────────────────────────────────────

export interface SendMfaCodeDto {
    challengeToken: string
    channel: MfaChannelValue
}

/** Rejected by the backend for MfaChannel.Totp — no send step, the code is on-device. */
export async function apiSendMfaCode(data: SendMfaCodeDto) {
    const raw = await apiClient.post<void>(endpointConfig.mfaSendCode, data)
    return handleResponse<ApiResponse<void>>(raw)
}

export interface VerifyMfaDto {
    challengeToken: string
    code: string
    channel: MfaChannelValue
}

export interface VerifyMfaResult {
    accessToken: string
}

/** Success sets the rotated `refresh_token` cookie server-side, same as /auth/login. */
export async function apiVerifyMfa(data: VerifyMfaDto) {
    const raw = await apiClient.post<VerifyMfaResult>(
        endpointConfig.mfaVerify,
        data,
    )
    return handleResponse<ApiResponse<VerifyMfaResult>>(raw)
}

// ── Account MFA management (authenticated) ──────────────────────────────────

export interface EnableMfaResult {
    requiresConfirmation: boolean
    /** Populated for MfaChannel.Totp only. */
    secret?: string | null
    /** Populated for MfaChannel.Totp only — the otpauth:// URI for an authenticator app. */
    provisioningUri?: string | null
}

export async function apiEnableMfa(channel: MfaChannelValue) {
    const raw = await apiClient.post<EnableMfaResult>(
        endpointConfig.accountMfaEnable,
        { channel },
    )
    return handleResponse<ApiResponse<EnableMfaResult>>(raw)
}

export interface ConfirmMfaResult {
    /** Empty when the user already has an unused recovery-code set from a previously confirmed channel. */
    recoveryCodes: string[]
}

export async function apiConfirmMfa(channel: MfaChannelValue, code?: string) {
    const raw = await apiClient.post<ConfirmMfaResult>(
        endpointConfig.accountMfaConfirm,
        { channel, code },
    )
    return handleResponse<ApiResponse<ConfirmMfaResult>>(raw)
}

/** Re-auth via password OR code (whichever the caller has handy). Cascades to revoking all refresh tokens. */
export async function apiDisableMfa(
    channel: MfaChannelValue,
    password?: string,
    code?: string,
) {
    const raw = await apiClient.post<void>(endpointConfig.accountMfaDisable, {
        channel,
        password,
        code,
    })
    return handleResponse<ApiResponse<void>>(raw)
}

export interface RegenerateRecoveryCodesResult {
    recoveryCodes: string[]
}

export async function apiRegenerateRecoveryCodes(
    password?: string,
    totpCode?: string,
) {
    const raw = await apiClient.post<RegenerateRecoveryCodesResult>(
        endpointConfig.accountMfaRecoveryCodesRegenerate,
        { password, totpCode },
    )
    return handleResponse<ApiResponse<RegenerateRecoveryCodesResult>>(raw)
}
