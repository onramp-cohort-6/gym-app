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
    /** The delayed self-service MFA reset by email is offered on the sign-in challenge (email service active). */
    mfaResetByEmail?: boolean
    /** S9 sign-in gate switch (platform default, off). */
    forceEmailVerificationAtSignIn?: boolean
    /** Phase 6: a confirmed phone number (international form, e.g. +961 3 123 456) is accepted as the sign-in identifier. */
    phoneLogin?: boolean
    /** Phase 9: Google sign-in is configured AND switched on. False (the default) = no button, no Google script. */
    googleSignIn?: boolean
    /** The public Google Web client id Google Identity Services needs; null while `googleSignIn` is false. */
    googleClientId?: string | null
}
