/**
 * App-level feature flags from GET /settings. Read once on boot and used to
 * decide which not-yet-fully-live auth affordances to show (email
 * verification gate, MFA challenge, etc.) — branch on these, never hardcode.
 */
export interface IAppSettings {
    requireEmailVerification: boolean
    mfaFeatureEnabled: boolean
    /** Self-service password reset by emailed code is available (email service active). */
    passwordResetByEmail?: boolean
    /** S9 sign-in gate switch (platform default, off). */
    forceEmailVerificationAtSignIn?: boolean
}
