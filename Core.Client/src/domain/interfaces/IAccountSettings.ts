import type { Gender } from '../constants/gender.constant'

/**
 * Matches PUT /account/profile. Addresses and phone numbers are NOT part of
 * this payload — both are their own CRUD resources now
 * (GET/POST/PUT/DELETE /account/addresses and /account/phone-numbers,
 * confirmed against AccountController.cs). The Bruno example for this
 * endpoint still shows leftover flat `address`/`postcode`/`city`/`country`/
 * `phoneNumber` fields — same story `location`/`dialCode` had earlier before
 * being dropped — so they're deliberately omitted here.
 *
 * `username` isn't in the confirmed request body either (no self-service
 * username endpoint is documented) — kept here anyway since sending an
 * extra property the backend doesn't recognize is harmless (silently
 * ignored), unlike the addresses array which was a genuine type mismatch
 * that caused a real "Validation failed." error. It may simply not persist
 * until a real endpoint exists — flagged in the UI.
 */
export interface ProfileFormValues {
    firstName: string
    lastName: string
    /** Read-only here — changing email is a separate, password-confirmed flow (PUT /users/me/email), not part of this form. */
    email: string
    username: string
    birthday: string
    gender: Gender | null
}

export interface SecurityFormValues {
    currentPassword: string
    newPassword: string
    confirmNewPassword: string
}

export interface NotificationSettings {
    desktop: boolean
    unreadMessageBadge: boolean
    email: string[]
    notifymeAbout: string
}

export interface PaymentMethod {
    cardId: string
    cardHolderName: string
    cardType: 'VISA' | 'MASTER'
    expMonth: string
    expYear: string
    last4Number: string
    primary: boolean
}

export interface BillingSettings {
    currentPlan: {
        plan: string
        status: string
        billingCycle: string
        nextPaymentDate: number
        amount: number
    }
    paymentMethods: PaymentMethod[]
    transactionHistory: {
        id: string
        item: string
        status: string
        amount: number
        date: number
    }[]
}

/**
 * One field in an integration's developer-defined settings schema — parsed from
 * `Integration.settingsSchemaJson`. Drives a generic, integration-agnostic settings
 * form: every integration (Resend, Cloudflare, ...) renders through the same component,
 * no per-integration frontend code.
 */
export interface IntegrationSettingsField {
    key: string
    label: string
    type: 'text' | 'secret'
    required: boolean
}

/** Matches `AppIntegrationResponse` (`GetAppIntegrationsQuery.cs`). */
export interface Integration {
    id: string
    code: string
    name: string
    description: string
    img: string | null
    category: string
    isEnabled: boolean
    /** First 5 characters of the saved secret plus bullets (for example `re_Ab••••••••`), or null when none is set. Never the full value. */
    secretMasked: string | null
    /** True when a secret is saved. Older backends omit it: fall back to `secretMasked != null`. */
    hasSecret?: boolean
    /** True when a key is saved but this server cannot read it (it was saved under another app folder or key ring): re-enter it. */
    secretUnreadable?: boolean
    /** Raw JSON array of `IntegrationSettingsField` — `null` until this integration ships a schema. */
    settingsSchemaJson: string | null
    /** Raw JSON object of the current non-secret settings values — `null` until an admin saves any. */
    settingsJson: string | null
}

/** One saved email template of the Resend integration, stored (as a JSON string) in the `templatesJson` setting. */
export interface SavedEmailTemplate {
    /** Resend template alias or id — what the backend sends. */
    alias: string
    /** Friendly name shown in the picker. */
    label: string
    /** Default subject for this template (may be empty). */
    subject: string
}

/** One published template returned by the Resend account (`GET /integrations/{id}/resend-templates`). */
export interface ResendPublishedTemplate {
    id: string
    alias: string | null
    name: string
}

/** Body of `POST /integrations/{id}/send-test-email`. Plain message, the shared code template, or a named template. */
export interface SendTestEmailPayload {
    to: string
    subject?: string
    body?: string
    useCodeTemplate?: boolean
    templateAlias?: string
    variables?: Record<string, string>
}
