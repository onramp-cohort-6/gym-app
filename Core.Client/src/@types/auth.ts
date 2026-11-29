export type SignInCredential = {
    /** Email address or username — the backend treats a value containing `@`
     *  as an email and anything else as a username. Sent as `identifier` on
     *  POST /auth/login. */
    identifier: string
    password: string
}

export type SignInResponse = {
    accessToken: string
    /** Set when the account must rotate its credentials (seeded admin) before
     *  doing anything else — the backend rejects all other calls meanwhile. */
    mustChangeCredentials?: boolean
    /** Set when an admin created/reset this account (or the organisation requires a new
     *  password) — only the password change is reachable meanwhile. */
    mustChangePassword?: boolean
}

/**
 * The backend's login response can branch into an MFA challenge instead of a
 * straight access token when `mfaFeatureEnabled` is on and the account has at
 * least one channel enabled. `availableChannels`/`preferredChannel` are the
 * backend's `MfaChannel` enum — serialized as plain integers (no
 * `JsonStringEnumConverter` registered), never strings. See
 * `domain/constants/mfaChannel.constant.ts` for the value → label mapping.
 */
export type MfaChallengeResponse = {
    mfaChallengeToken: string
    availableChannels: number[]
    preferredChannel: number
}

export type SignInResult = SignInResponse | MfaChallengeResponse

export function isMfaChallenge(
    result: SignInResult,
): result is MfaChallengeResponse {
    return 'mfaChallengeToken' in result
}

/** Carried via router `state` from SignIn to MfaVerify — never persisted. */
export type MfaVerifyLocationState = {
    challengeToken: string
    availableChannels: number[]
    preferredChannel: number
    /** Used to re-derive the session user after a successful challenge, same as a normal sign-in. */
    email?: string
}

/** Register only returns the new user's id — it does not log the user in. */
export type SignUpResponse = string

export type SignUpCredential = {
    firstName: string
    lastName: string
    email: string
    password: string
    /** Optional — follows the shared username rules (see `usernameRules.ts`). */
    username?: string
}

/** `identifier` is an email or a username; the backend always answers success. */
export type ForgotPassword = {
    identifier: string
}

export type ResetPassword = {
    identifier: string
    code: string
    newPassword: string
}

export type AuthRequestStatus = 'success' | 'failed' | 'mfa_required' | ''

export type AuthResult = Promise<{
    status: AuthRequestStatus
    message: string
}>

export type User = {
    userId?: string | null
    avatar?: string | null
    userName?: string | null
    email?: string | null
    authority?: string[]
    /** The access token's workspace claim (`workspace_id`) — which workspace this token is currently scoped
     * to (Phase 19). Changes on every workspace switch, unlike `userId`, so components that
     * need to react to a switch (not just a fresh login) should key off this, not `userId`. */
    workspaceId?: string | null
    /** Mirrors the `must_change_credentials` claim — while true the app routes the
     * session to /force-change-credentials and the API rejects everything else. */
    mustChangeCredentials?: boolean
    /** Mirrors the `must_change_password` claim (UX hint) — while true the app routes the
     * session to /force-change-password and the API answers 403 Auth.PasswordChangeRequired. */
    mustChangePassword?: boolean
    /** Mirrors the `support_session` claim: a platform admin or support user acting as a chosen role
     * in an organisation (S6). The token is short and not refreshable; a banner shows while true. */
    supportSession?: boolean
    /** The support token's expiry (`exp`, seconds since epoch) for the banner countdown. */
    supportSessionEndsAt?: number | null
}

export type Token = {
    accessToken: string
    refereshToken?: string
}
