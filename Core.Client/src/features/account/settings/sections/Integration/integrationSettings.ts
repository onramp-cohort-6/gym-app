import type { SavedEmailTemplate } from '@/domain/interfaces/IAccountSettings'

/** The setting that carries the saved templates (a JSON-encoded array held in a string value). */
export const TEMPLATES_KEY = 'templatesJson'

/** Marks the plain test message / the shared code template in the test panel's picker. */
export const PLAIN_TEST_CHOICE = 'plain'
export const CODE_TEMPLATE_CHOICE = 'code'
export const SAVED_TEMPLATE_PREFIX = 'tpl:'

export interface LimitFieldMeta {
    label: string
    unit: string
    help: string
    /** What the backend uses when the field is left empty — shown as the placeholder. */
    defaultValue: string
}

/**
 * Friendly labels for the rate-limit settings. The schema only knows a key and a short label;
 * these add the unit, the help text and the default the backend applies when a value is empty.
 * Every value is saved as a plain string (the settings object only holds strings).
 */
export const LIMIT_FIELDS: Record<string, LimitFieldMeta> = {
    inviteCooldownMinutes: {
        label: 'Invite cooldown',
        unit: 'minutes',
        help: 'How long to wait before the same person can be invited to the same workspace again.',
        defaultValue: '5',
    },
    passwordResetCooldownMinutes: {
        label: 'Password reset cooldown',
        unit: 'minutes',
        help: 'How long to wait before the same account can ask for another reset code.',
        defaultValue: '1',
    },
    verificationCooldownSeconds: {
        label: 'Verification code resend cooldown',
        unit: 'seconds',
        help: 'How long to wait before another email verification code can be sent to the same person.',
        defaultValue: '60',
    },
    maxCodesPerHour: {
        label: 'Codes per person per hour',
        unit: 'codes',
        help: 'The most verification and reset codes one person can receive in an hour.',
        defaultValue: '5',
    },
    smsCooldownSeconds: {
        label: 'SMS cooldown',
        unit: 'seconds',
        help: 'How long to wait before the same phone number can get another SMS.',
        defaultValue: '60',
    },
    whatsappCooldownSeconds: {
        label: 'WhatsApp cooldown',
        unit: 'seconds',
        help: 'How long to wait before the same phone number can get another WhatsApp message.',
        defaultValue: '60',
    },
    maxMessagesPerHour: {
        label: 'Messages per person per hour',
        unit: 'messages',
        help: 'The most SMS and WhatsApp messages one person can receive in an hour.',
        defaultValue: '10',
    },
    pushCooldownSeconds: {
        label: 'Push cooldown',
        unit: 'seconds',
        help: 'How long to wait before the same device can get another push notification. 0 means no limit.',
        defaultValue: '0',
    },
}

export const isLimitKey = (key: string): boolean => key in LIMIT_FIELDS

/** Keeps digits only, so a limit can never hold text. */
export const digitsOnly = (value: string): string => value.replace(/\D/g, '')

/** Reads the saved templates out of the settings; anything malformed is treated as "none saved". */
export const parseTemplates = (
    raw: string | undefined,
): SavedEmailTemplate[] => {
    if (!raw) return []
    try {
        const parsed: unknown = JSON.parse(raw)
        if (!Array.isArray(parsed)) return []
        return parsed.flatMap((item): SavedEmailTemplate[] => {
            if (typeof item !== 'object' || item === null) return []
            const record = item as Record<string, unknown>
            const alias =
                typeof record.alias === 'string' ? record.alias.trim() : ''
            if (!alias) return []
            return [
                {
                    alias,
                    label:
                        typeof record.label === 'string' && record.label.trim()
                            ? record.label
                            : alias,
                    subject:
                        typeof record.subject === 'string'
                            ? record.subject
                            : '',
                },
            ]
        })
    } catch {
        return []
    }
}

export const serializeTemplates = (templates: SavedEmailTemplate[]): string =>
    JSON.stringify(templates)
