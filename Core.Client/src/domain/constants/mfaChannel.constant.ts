/**
 * Matches the backend's `MfaChannel` enum exactly (`Core.Domain.Identity.MfaChannel`).
 * No `JsonStringEnumConverter` is registered on the backend, so these serialize as
 * plain integers over the wire, not strings — branch/compare on the numeric value.
 */
export const MFA_CHANNEL_OPTIONS = [
    { value: 0, label: 'Authenticator app (TOTP)' },
    { value: 1, label: 'Email' },
    { value: 2, label: 'SMS' },
    { value: 3, label: 'WhatsApp' },
    { value: 4, label: 'Push notification' },
] as const

export type MfaChannelValue = (typeof MFA_CHANNEL_OPTIONS)[number]['value']

export function mfaChannelLabel(channel: MfaChannelValue | number): string {
    return (
        MFA_CHANNEL_OPTIONS.find((o) => o.value === channel)?.label ??
        `Channel ${channel}`
    )
}

/** TOTP needs no send-code step — the code is generated on-device. Sending one
 *  for this channel is rejected by the backend ("Mfa.TotpNotDispatchable"). */
export const MFA_CHANNEL_TOTP: MfaChannelValue = 0
