import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'
import endpointConfig from '@/configs/endpoint.config'
import type {
    ProfileFormValues,
    SecurityFormValues,
    NotificationSettings,
    BillingSettings,
    Integration,
    ResendPublishedTemplate,
    SendTestEmailPayload,
} from '@/domain/interfaces/IAccountSettings'

export async function apiGetAccountProfile() {
    const raw = await apiClient.get<ProfileFormValues>(
        endpointConfig.accountProfile,
    )
    return handleResponse<ApiResponse<ProfileFormValues>>(raw)
}

export async function apiUpdateAccountProfile(data: ProfileFormValues) {
    // email is deliberately excluded — PUT /account/profile doesn't accept it
    // (confirmed against bruno/account/update-profile.bru); changing email is
    // a separate, password-confirmed endpoint (PUT /users/me/email).
    // eslint-disable-next-line @typescript-eslint/no-unused-vars
    const { email, ...payload } = data
    const raw = await apiClient.put<null>(
        endpointConfig.accountProfile,
        payload,
    )
    return handleResponse<ApiResponse<null>>(raw)
}

export async function apiUpdateAccountSecurity(data: SecurityFormValues) {
    const raw = await apiClient.put<null>(endpointConfig.accountSecurity, data)
    return handleResponse<ApiResponse<null>>(raw)
}

export async function apiGetNotificationSettings() {
    const raw = await apiClient.get<NotificationSettings>(
        endpointConfig.accountNotifications,
    )
    return handleResponse<ApiResponse<NotificationSettings>>(raw)
}

export async function apiUpdateNotificationSettings(
    data: NotificationSettings,
) {
    const raw = await apiClient.put<null>(
        endpointConfig.accountNotifications,
        data,
    )
    return handleResponse<ApiResponse<null>>(raw)
}

export async function apiGetBillingSettings() {
    const raw = await apiClient.get<BillingSettings>(
        endpointConfig.accountBilling,
    )
    return handleResponse<ApiResponse<BillingSettings>>(raw)
}

export async function apiGetIntegrations() {
    const raw = await apiClient.get<Integration[]>(
        endpointConfig.accountIntegrations,
    )
    return handleResponse<ApiResponse<Integration[]>>(raw)
}

// Both functions below hit UpdateAppIntegrationCommand, which returns the full
// updated AppIntegrationResponse (not null) — matches Integration exactly, so the
// caller can replace its local row from the response instead of guessing at it.

export async function apiToggleIntegration(id: string, isEnabled: boolean) {
    // Body matches UpdateAppIntegrationCommand's patch-style fields exactly
    // (isEnabled, not active) — every omitted field is left untouched server-side.
    const raw = await apiClient.put<Integration>(
        `${endpointConfig.accountIntegrations}/${id}`,
        { isEnabled },
    )
    return handleResponse<ApiResponse<Integration>>(raw)
}

export async function apiUpdateIntegrationSettings(
    id: string,
    settings: Record<string, string>,
    secret?: string,
) {
    // `secret` is only sent when the admin actually typed a new one — AppIntegration
    // has a single encrypted-at-rest secret slot (SecretEncrypted), separate from the
    // non-secret `settings` values, which round-trip through SettingsJson instead.
    const raw = await apiClient.put<Integration>(
        `${endpointConfig.accountIntegrations}/${id}`,
        {
            settingsJson: JSON.stringify(settings),
            ...(secret ? { secret } : {}),
        },
    )
    return handleResponse<ApiResponse<Integration>>(raw)
}

export interface ChangeInitialCredentialsDto {
    newEmail: string
    newUsername: string
    currentPassword: string
    newPassword: string
}

/** POST /account/credentials/initial — atomic email+password rotation for
 *  sessions whose token carries must_change_credentials. The only account
 *  write the backend allows while the flag is set. */
export async function apiChangeInitialCredentials(
    data: ChangeInitialCredentialsDto,
) {
    const raw = await apiClient.post<void>(
        endpointConfig.accountCredentialsInitial,
        data,
    )
    return handleResponse<ApiResponse<void>>(raw)
}

export interface SendTestEmailResult {
    success: boolean
    error: string | null
}

/**
 * POST /integrations/{id}/send-test-email — a plain message (`subject` + `body`), the shared
 * one-time-code template (`useCodeTemplate`), or a published template by `templateAlias` with
 * optional `variables` and a `subject` override.
 */
export async function apiSendTestEmail(
    id: string,
    payload: SendTestEmailPayload,
) {
    const raw = await apiClient.post<SendTestEmailResult>(
        `${endpointConfig.accountIntegrations}/${id}/send-test-email`,
        payload,
    )
    return handleResponse<ApiResponse<SendTestEmailResult>>(raw)
}

export interface ResendTemplatesResult {
    templates: ResendPublishedTemplate[]
    /** Set when the key cannot list templates (for example a sending-only key). */
    error?: string | null
}

/** GET /integrations/{id}/resend-templates — the published templates of the Resend account behind the saved key. */
export async function apiGetResendTemplates(id: string) {
    const raw = await apiClient.get<ResendTemplatesResult>(
        `${endpointConfig.accountIntegrations}/${id}/resend-templates`,
    )
    return handleResponse<ApiResponse<ResendTemplatesResult>>(raw)
}

// ── Email verification (S9) ────────────────────────────────────────────────
// All three stay reachable while the sign-in gate is on. Stable error codes the UI branches on:
// Auth.InvalidVerificationCode (401), Email.ResendTooSoon / Email.TooManyCodes (409),
// Email.AlreadyVerified (409), User.EmailTaken (409), Email.Unchanged (422), Feature.Disabled (403).

/** Confirms the signed-in user's email with the 6-digit code from the verification email. */
export async function apiVerifyEmailCode(code: string) {
    const raw = await apiClient.post<null>(endpointConfig.emailVerify, { code })
    return handleResponse<ApiResponse<null>>(raw)
}

/** Sends a new 6-digit code (60 s cooldown, 5 per hour). */
export async function apiResendEmailVerification() {
    const raw = await apiClient.post<null>(
        endpointConfig.emailResendVerification,
        {},
    )
    return handleResponse<ApiResponse<null>>(raw)
}

/** Replaces a still-unverified address and sends a new code to it. */
export async function apiCorrectEmail(newEmail: string) {
    const raw = await apiClient.put<null>(endpointConfig.emailCorrect, {
        newEmail,
    })
    return handleResponse<ApiResponse<null>>(raw)
}
