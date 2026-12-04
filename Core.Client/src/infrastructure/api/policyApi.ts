import endpointConfig from '@/configs/endpoint.config'
import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'
import type { MfaChannelValue } from '@/domain/constants/mfaChannel.constant'

/** The capability names `GET /me/policy` reports — a frozen backend contract, camelCase. */
export const CAPABILITY_NAMES = [
    'emailVerification',
    'mfaTotp',
    'mfaEmail',
    'mfaSms',
    'mfaWhatsApp',
    'mfaPush',
    'notificationEmail',
    'notificationSms',
    'notificationWhatsApp',
    'notificationPush',
    'securityAlertEmails',
    'invites',
    'sendTestEmail',
    'passwordResetEmail',
    'googleSignIn',
    'phoneVerification',
    'mfaResetEmail',
] as const

export type CapabilityName = (typeof CAPABILITY_NAMES)[number]

/**
 * Wire shape of `payload`. Unlike every other MFA enum on the wire (plain integers), `mfaChannels`
 * is a list of enum NAMES — `Totp`, `Email`, `Sms`, `WhatsApp`, `PushNotification` — because the
 * query builds it with `ToString()`. Mapped explicitly below; unknown names are dropped.
 */
interface MePolicyDto {
    capabilities: Partial<Record<CapabilityName, boolean>>
    mfaChannels: string[]
    /** S7 retire-before-off: the channel being switched off and when it stops working. */
    mfaChannelRetiring?: { channel: string; deadline: string } | null
    /** S9: the caller must verify their email now (the sign-in gate applies to them). */
    mustVerifyEmail?: boolean
    /** Feature-registry keys usable by the caller in the session organisation. */
    features?: string[]
    /** A platform admin who has not finished the first-run setup wizard. */
    setupRequired?: boolean
}

const MFA_CHANNEL_BY_WIRE_NAME: Record<string, MfaChannelValue> = {
    Totp: 0,
    Email: 1,
    Sms: 2,
    WhatsApp: 3,
    PushNotification: 4,
}

/** The policy as the UI consumes it: every capability is a boolean, channels are the numeric enum. */
export interface MePolicy {
    capabilities: Record<CapabilityName, boolean>
    mfaChannels: MfaChannelValue[]
    /** The channel the platform admin is retiring and its deadline (banner data), or null. */
    mfaChannelRetiring: { channel: MfaChannelValue; deadline: string } | null
    /** S9: route to the verification screen; every other call is refused until it is done. */
    mustVerifyEmail: boolean
    /** Feature-registry keys usable by the caller in the session organisation (fail closed: empty). */
    features: string[]
    /** True for a platform admin who must finish the first-run setup wizard (route to /setup). */
    setupRequired: boolean
}

/** A capability the backend didn't report is treated as off (fail closed). */
function toMePolicy(dto: MePolicyDto): MePolicy {
    const capabilities = Object.fromEntries(
        CAPABILITY_NAMES.map((name) => [
            name,
            dto.capabilities?.[name] === true,
        ]),
    ) as Record<CapabilityName, boolean>
    const mfaChannels = (dto.mfaChannels ?? []).flatMap((name) =>
        name in MFA_CHANNEL_BY_WIRE_NAME
            ? [MFA_CHANNEL_BY_WIRE_NAME[name]]
            : [],
    )
    const retiringWire = dto.mfaChannelRetiring
    const mfaChannelRetiring =
        retiringWire && retiringWire.channel in MFA_CHANNEL_BY_WIRE_NAME
            ? {
                  channel: MFA_CHANNEL_BY_WIRE_NAME[retiringWire.channel],
                  deadline: retiringWire.deadline,
              }
            : null
    return {
        capabilities,
        mfaChannels,
        mfaChannelRetiring,
        mustVerifyEmail: dto.mustVerifyEmail === true,
        features: Array.isArray(dto.features) ? dto.features : [],
        setupRequired: dto.setupRequired === true,
    }
}

/** A UI hint only — the API gate is the truth and answers 403 `Feature.Disabled`. */
export async function apiGetMyPolicy(): Promise<MePolicy | null> {
    const raw = await apiClient.get<MePolicyDto>(endpointConfig.mePolicy)
    const res = await handleResponse<ApiResponse<MePolicyDto>>(raw)
    return res.data ? toMePolicy(res.data) : null
}
