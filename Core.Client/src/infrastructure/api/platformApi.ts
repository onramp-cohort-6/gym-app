import endpointConfig from '@/configs/endpoint.config'
import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'
import type { MfaChannelValue } from '@/domain/constants/mfaChannel.constant'

/** `GET /platform/mfa/channels` item — channel names are the enum NAMES on the wire. */
export interface MfaChannelState {
    channel: string
    enabled: boolean
    serviceActive: boolean
    usable: boolean
    canEnable: boolean
    /** Stable code when it cannot be enabled: `Mfa.ServiceInactive` | `Mfa.FeatureOff`. */
    reason: string | null
    retiringDeadline: string | null
}

export interface MfaChannelImpact {
    channel: string
    affected: number
    stranded: number
}

export interface SetMfaChannelResult {
    channel: string
    /** `Enabled` | `Disabled` | `Retiring`. */
    state: string
    retireDeadline: string | null
}

export const MFA_CHANNEL_WIRE_NAMES: Record<string, MfaChannelValue> = {
    Totp: 0,
    Email: 1,
    Sms: 2,
    WhatsApp: 3,
    PushNotification: 4,
}

export async function apiGetMfaChannels() {
    const raw = await apiClient.get<MfaChannelState[]>(
        endpointConfig.platformMfaChannels,
    )
    return handleResponse<ApiResponse<MfaChannelState[]>>(raw)
}

export async function apiGetMfaChannelImpact(channel: MfaChannelValue) {
    const raw = await apiClient.get<MfaChannelImpact>(
        endpointConfig.platformMfaChannelImpact(channel),
    )
    return handleResponse<ApiResponse<MfaChannelImpact>>(raw)
}

export async function apiSetMfaChannel(
    channel: MfaChannelValue,
    body: {
        enabled: boolean
        password: string
        retireFirst?: boolean
        retireDays?: number
    },
) {
    const raw = await apiClient.post<SetMfaChannelResult>(
        endpointConfig.platformMfaChannel(channel),
        body,
    )
    return handleResponse<ApiResponse<SetMfaChannelResult>>(raw)
}

export interface StartSupportSessionResult {
    accessToken: string
    expiresAt: string
    workspaceId: string
    roleId: string
    workspaceName: string
    roleName: string
}

/** Starts a support session: a SHORT access token acting as the chosen role (never refreshable). */
export async function apiStartSupportSession(body: {
    workspaceId: string
    roleId: string
    password: string
}) {
    const raw = await apiClient.post<StartSupportSessionResult>(
        endpointConfig.platformSupportSessions,
        body,
    )
    return handleResponse<ApiResponse<StartSupportSessionResult>>(raw)
}

export async function apiEndSupportSession() {
    const raw = await apiClient.post<null>(
        endpointConfig.platformSupportSessionsEnd,
        {},
    )
    return handleResponse<ApiResponse<null>>(raw)
}

export interface AssistantGrant {
    workspaceId: string
    workspaceName: string
    roleId: string
    roleName: string
}

export interface AssistantSummary {
    userId: string
    email: string | null
    username: string | null
    firstName: string | null
    lastName: string | null
    isActive: boolean
    grants: AssistantGrant[]
}

export async function apiGetAssistants() {
    const raw = await apiClient.get<AssistantSummary[]>(
        endpointConfig.platformAssistants,
    )
    return handleResponse<ApiResponse<AssistantSummary[]>>(raw)
}

export async function apiCreateAssistant(body: {
    email?: string
    username?: string
    password: string
    firstName?: string
    lastName?: string
}) {
    const raw = await apiClient.post<string>(
        endpointConfig.platformAssistants,
        body,
    )
    return handleResponse<ApiResponse<string>>(raw)
}

/** Replaces the support user's grants wholesale. */
export async function apiSetAssistantGrants(
    userId: string,
    grants: { workspaceId: string; roleId: string }[],
) {
    const raw = await apiClient.put<null>(
        endpointConfig.platformAssistantGrants(userId),
        { grants },
    )
    return handleResponse<ApiResponse<null>>(raw)
}

export interface FlaggedMember {
    userId: string
    email: string
    firstName: string | null
    lastName: string | null
    domain: string
}

/** Managed organisations only: replaces the allowed email domains. */
export async function apiSetAllowedDomains(
    workspaceId: string,
    domains: string[],
) {
    const raw = await apiClient.put<null>(
        endpointConfig.workspaceAllowedDomains(workspaceId),
        { domains },
    )
    return handleResponse<ApiResponse<null>>(raw)
}

export async function apiGetFlaggedMembers(workspaceId: string) {
    const raw = await apiClient.get<FlaggedMember[]>(
        endpointConfig.workspaceFlaggedMembers(workspaceId),
    )
    return handleResponse<ApiResponse<FlaggedMember[]>>(raw)
}

/**
 * Support override (S9): mark a user's email verified and/or replace it. Platform admin, or a support
 * user for members of granted organisations. A replaced address stays unverified (and gets a new code)
 * unless `markVerified` is true. 403 `Email.OverrideNotAllowed` / `Users.TargetIsPlatformAdmin`,
 * 409 `User.EmailTaken`.
 */
export async function apiSetUserEmailVerification(
    userId: string,
    body: { email?: string | null; markVerified: boolean },
) {
    const raw = await apiClient.post<null>(
        endpointConfig.platformUserEmail(userId),
        body,
    )
    return handleResponse<ApiResponse<null>>(raw)
}

/** Emergency result: the caller's new access token (the caller stays signed in). */
export interface RevokeAllSessionsResult {
    accessToken: string
    mustChangeCredentials: boolean
}

/** Revokes every session of every user. Needs the caller's password, and the MFA code when MFA is on. */
export async function apiRevokeAllSessions(body: {
    password: string
    code?: string
}) {
    const raw = await apiClient.post<RevokeAllSessionsResult>(
        endpointConfig.platformRevokeAllSessions,
        body,
    )
    return handleResponse<ApiResponse<RevokeAllSessionsResult>>(raw)
}
