/**
 * Feature flags — one switch per feature that isn't usable yet.
 *
 * This starter is the reference template every tenant project copies. Some screens
 * exist ahead of their backend (or ahead of a real provider being configured), so
 * every feature that isn't usable yet is marked `comingSoon` here and its UI shows
 * a "Coming soon" badge/notice instead of silently failing.
 *
 * Each entry carries two texts:
 * - `message` — the ONLY text the UI renders (badge tooltip, notice body). One
 *   short friendly sentence in plain language: *what* + *coming soon*, plus an
 *   optional "meanwhile" hint when one exists. No endpoints, HTTP codes, config
 *   keys, phase numbers, or blame.
 * - `devNote` — the technical reason (endpoints, provider stubs, rollout order),
 *   written for developers. Never rendered.
 * `phase` is the backend Plan.md phase that builds the feature, if scheduled —
 * also developer-only, never rendered.
 *
 * INHERITING APP: flip an entry to `'available'` once its backend phase is built
 * or its provider is configured (see the backend's Plan.md for the phase list).
 * No env vars — this file is the one place the project edits.
 */

import type { CapabilityName } from '@/infrastructure/api/policyApi'
import type { MfaChannelValue } from '@/domain/constants/mfaChannel.constant'

export type FeatureStatus = 'available' | 'comingSoon'

export interface FeatureFlag {
    status: FeatureStatus
    /** The backend Plan.md phase that builds the feature, if scheduled. Never rendered. */
    phase?: number
    /** User-facing text rendered by the badge tooltip / notice — plain language, no jargon. */
    message: string
    /** Developer-facing reason (endpoints, provider stubs, rollout). Never rendered. */
    devNote: string
}

const comingSoon = (
    message: string,
    devNote: string,
    phase?: number,
): FeatureFlag => ({
    status: 'comingSoon',
    phase,
    message,
    devNote,
})

export const FEATURE_FLAGS = {
    gymMemberPicker: comingSoon(
        'Sending to hand-picked members is coming soon. For now you can send to everyone in your gym.',
        'GET /gyms/mine/members is still a [Stub] (GymAdminStubsController) and returns sample people; the real list is #173. Until then the compose page offers only "Everyone in my gym" and makes no members request. Flip to available once #173 lands and re-add the member picker.',
    ),
    knowledgePdfUpload: comingSoon(
        'Uploading a PDF is coming soon. For now you can paste its text.',
        'POST /media/uploads accepts images only: MediaKind has no PDF value and Media:AllowedImageTypes lists JPEG, PNG and WebP, so a PDF can never become the mediaAssetId that POST /knowledge/documents needs. Flip to available once the server takes PDFs, and add the file picker to the knowledge base form (features/gym/knowledge).',
    ),
    // ─── Auth pages ────────────────────────────────────────────────────────────
    otpVerification: comingSoon(
        'This verification page is coming soon. Two-factor codes are verified when you sign in.',
        'Standalone OTP page left over from the template \u2014 it simulates success on a timer and has no endpoint. Real MFA verification happens at /mfa-verify.',
    ),
    socialLogin: comingSoon(
        'Signing in with Google is coming soon. It switches on once your administrator connects a Google client.',
        'Phase 9 is built and tested against a fake validator, but a real Google round trip was never run. The UI is driven by GET /settings googleSignIn (false with no GoogleSignIn:ClientId): the button is hidden and no Google script loads; only the settings "Connected accounts" tab shows this notice. Flip to available after verifying a real round trip.',
        9,
    ),

    pushDevices: comingSoon(
        'Managing your push devices is coming soon. It switches on once your administrator connects push notifications.',
        'Phase 7 is built and tested against a fake sender, but a real Firebase send was never run (no credentials). The settings "Push devices" tab lists and removes devices (GET/DELETE /account/push-devices) and sends a test push; this page makes no request while flagged. Browser registration (permission click, FCM token, service worker, foreground toast; src/infrastructure/push/webPush.ts, lazy Firebase chunk, VITE_FIREBASE_* in .env.example) is built but was never run against a real Firebase project; no Firebase code loads while flagged. Flip to available after a real registration and a real send arrive on a real browser.',
        7,
    ),

    phoneConfirmation: comingSoon(
        'Confirming a phone number by text message is coming soon. It switches on once your administrator connects an SMS service.',
        'Phase 6 is built and tested against a fake SMS sender and a fake Twilio HTTP handler; a real Twilio round trip was never run. The UI is driven by the policy capability phoneVerification (false while the SMS service is inactive): the Confirm button is hidden, this badge shows, and no request is made. Flip to available after verifying a real SMS round trip.',
        6,
    ),

    mfaResetByEmail: comingSoon(
        'Resetting your two-factor sign-in by email is coming soon. It switches on once your administrator connects an email service.',
        'Phase 8 path 2 is built and tested against a fake email sender; no real email was ever sent. The UI is driven by GET /settings mfaResetByEmail (the mfaResetEmail capability, false while the email service is inactive): the "lost your methods" control on the challenge screen is disabled with this badge and /mfa-reset shows this notice, and no request is made. The cancel page (/mfa-reset/cancel) is deliberately not gated: a pending reset can always be stopped. Flip to available after a real email round trip.',
        8,
    ),

    // ─── Demo-data views ───────────────────────────────────────────────────────
    aiUsage: comingSoon(
        'Sample data \u2014 real AI usage figures are coming soon.',
        'GET /ai-usage (docs/gym/api-contract.md, M11, P2) is not in the OpenAPI snapshot and the backend has no AI usage log writer yet, so the page shows made-up rows and makes no request while flagged. Flip to available once the route answers and AiUsageLogs rows are written.',
    ),
    dashboardAnalytics: comingSoon(
        'Sample data \u2014 live figures are coming soon.',
        'Every metric and chart on this page is hardcoded demo data \u2014 there is no analytics endpoint to wire it to yet.',
    ),
    changelogPage: comingSoon(
        'Sample data \u2014 real release notes are coming soon.',
        'This page shows the original template\u2019s release notes \u2014 the real GET /changelog endpoint exists but isn\u2019t wired here yet.',
    ),
    billingPage: comingSoon(
        'Billing is coming soon.',
        'GET /account/billing returns hardcoded stub data \u2014 no billing system exists on the roadmap.',
    ),

    // ─── Broken/unfinished surfaces ────────────────────────────────────────────
    profilePhoto: comingSoon(
        'Uploading profile photos is coming soon.',
        'Uploads succeed but the stored image URL 404s \u2014 the Local provider doesn\u2019t serve files yet (phase 1); Cloudflare R2 rollout is phase 4.',
        1,
    ),
    themeSync: comingSoon(
        'Syncing theme settings across devices is coming soon. Your choices stay on this device for now.',
        'GET/PUT /settings/theme 404s \u2014 server-side theme persistence isn\u2019t on the backend. Theme choices stay local for now.',
    ),
    roleCurrentPermissions: comingSoon(
        'Showing the permissions a role already has is coming soon. Saving a selection replaces the whole set for now.',
        'GET /api/v1/roles/{id}/permissions doesn\u2019t exist on the backend (RoleResponse carries no permissions) \u2014 the assign dialog would 404 on open. It opens empty instead; PUT /roles/{id}/permissions replaces the full set.',
    ),
    roleDelete: comingSoon(
        'Deleting roles is coming soon.',
        'DELETE /api/v1/roles/{id} doesn\u2019t exist on the backend \u2014 the delete button would 404.',
    ),
} as const satisfies Record<string, FeatureFlag>

export type FeatureKey = keyof typeof FEATURE_FLAGS

/**
 * Features that are NOT static: whether they are usable depends on the delivery services the
 * backend reports as active (`GET /me/policy`). A service is active only when a real provider is
 * configured and valid; with the default config only Totp is on. This is the ONE mapping table —
 * read it through `useMePolicy().isFeatureAvailable(key)`; there is no "Coming soon" badge for
 * these, an unavailable item is simply hidden. MFA channels follow the policy's `mfaChannels`
 * list (which is empty when MFA is off app-wide), everything else follows a capability flag.
 */
export const POLICY_FEATURES = {
    emailVerification: { capability: 'emailVerification' },
    inviteByEmail: { capability: 'invites' },
    mfaEmailChannel: { mfaChannel: 1 },
    mfaSmsChannel: { mfaChannel: 2 },
    mfaWhatsAppChannel: { mfaChannel: 3 },
    mfaPushChannel: { mfaChannel: 4 },
    notificationEmailChannel: { capability: 'notificationEmail' },
    notificationSmsChannel: { capability: 'notificationSms' },
    notificationWhatsAppChannel: { capability: 'notificationWhatsApp' },
} as const satisfies Record<
    string,
    { capability: CapabilityName } | { mfaChannel: MfaChannelValue }
>

export type PolicyFeatureKey = keyof typeof POLICY_FEATURES

export const featureFlag = (key: FeatureKey): FeatureFlag => FEATURE_FLAGS[key]

export const isFeatureAvailable = (key: FeatureKey): boolean =>
    FEATURE_FLAGS[key].status === 'available'
