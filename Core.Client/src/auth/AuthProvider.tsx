import { useEffect, useRef, useImperativeHandle, useState } from 'react'
import AuthContext from './AuthContext'
import { emitSessionLifecycleEvent } from './sessionLifecycle'
import appConfig from '@/configs/app.config'
import { useSessionUser } from '@/store/authStore'
import {
    apiSignIn,
    apiSignInWithGoogle,
    apiSignOut,
    apiSignUp,
} from '@/infrastructure/api/AuthService'
import { apiGetAppSettings } from '@/infrastructure/api/appSettingsApi'
import { apiGetAccountProfile } from '@/infrastructure/api/accountApi'
import { REDIRECT_URL_KEY } from '@/domain/constants/app.constant'
import { useNavigate } from 'react-router'
import {
    apiClient,
    tokenProvider,
    setUnauthorizedRedirect,
    UnauthorizedError,
    NetworkError,
    TooManyRequestsError,
} from '@/core'
import { onWorkspaceSessionEvent } from '@/infrastructure/http/client/ApiClient'
import toast from '@/kit/ui/toast'
import Notification from '@/kit/ui/Notification'
import i18n from '@/locales'
import { isMfaChallenge } from '@/@types/auth'
import Spinner from '@/kit/ui/Spinner'
import type {
    SignInCredential,
    SignUpCredential,
    SignInResult,
    AuthResult,
} from '@/@types/auth'
import type { IAppSettings } from '@/domain/interfaces/IAppSettings'
import type { ReactNode, Ref } from 'react'
import type { NavigateFunction } from 'react-router'

type AuthProviderProps = { children: ReactNode }

export type IsolatedNavigatorRef = {
    navigate: NavigateFunction
}

const IsolatedNavigator = ({ ref }: { ref: Ref<IsolatedNavigatorRef> }) => {
    const navigate = useNavigate()

    useImperativeHandle(ref, () => {
        return {
            navigate,
        }
    }, [navigate])

    return <></>
}

/**
 * Deliberately minimal: decodes only `sub` (user id), `platform_admin`,
 * and `permission` — no profile fetch, that's still out of scope.
 * `authority` merges the raw permission strings (e.g. "users.delete")
 * with the `super_admin` flag when the caller is a platform admin, matching
 * the convention the previous (pre-rebuild) code used.
 */
function decodeJwt(token: string): Record<string, unknown> {
    try {
        const payload = token.split('.')[1]
        return JSON.parse(atob(payload.replace(/-/g, '+').replace(/_/g, '/')))
    } catch {
        return {}
    }
}

function deriveUserFields(accessToken: string): {
    userId: string
    authority: string[]
    workspaceId: string | null
    mustChangeCredentials: boolean
    mustChangePassword: boolean
    supportSession: boolean
    supportSessionEndsAt: number | null
} {
    const claims = decodeJwt(accessToken)
    const permissions = Array.isArray(claims['permission'])
        ? (claims['permission'] as string[])
        : []
    const isPlatformAdmin = claims['platform_admin'] === 'true'
    const authority = isPlatformAdmin
        ? [...permissions, 'super_admin']
        : permissions
    const userId = typeof claims['sub'] === 'string' ? claims['sub'] : ''
    const workspaceClaim =
        typeof claims['workspace_id'] === 'string'
            ? claims['workspace_id']
            : null
    const mustChangeCredentials = claims['must_change_credentials'] === 'true'
    const mustChangePassword = claims['must_change_password'] === 'true'
    const supportSession = claims['support_session'] === 'true'
    const supportSessionEndsAt =
        supportSession && typeof claims['exp'] === 'number'
            ? claims['exp']
            : null
    return {
        userId,
        authority,
        workspaceId: workspaceClaim,
        mustChangeCredentials,
        mustChangePassword,
        supportSession,
        supportSessionEndsAt,
    }
}

function AuthProvider({ children }: AuthProviderProps) {
    const user = useSessionUser((state) => state.user)
    const setUser = useSessionUser((state) => state.setUser)
    const setSessionSignedIn = useSessionUser(
        (state) => state.setSessionSignedIn,
    )

    // The JWT carries no name — the header
    // dropdown (UserProfileDropdown) shows "Anonymous" until this resolves,
    // so it's fired right after we know a session is live, not lazily on
    // first visit to Settings. Best-effort: never blocks sign-in/boot.
    const loadUserName = () => {
        apiGetAccountProfile()
            .then((res) => {
                if (res.data?.firstName) {
                    setUser({ userName: res.data.firstName })
                }
            })
            .catch(() => undefined)
    }

    // The access token itself lives only inside tokenProvider (in memory).
    // This boolean is just a reactive mirror React components can subscribe to.
    const [isAuthenticated, setIsAuthenticated] = useState(false)
    const [isInitializing, setIsInitializing] = useState(true)
    const [settings, setSettings] = useState<IAppSettings | null>(null)

    const navigatorRef = useRef<IsolatedNavigatorRef>(null)

    const redirect = () => {
        const search = window.location.search
        const params = new URLSearchParams(search)
        const redirectUrl = params.get(REDIRECT_URL_KEY)

        // The redirect target comes from the query string: only an in-app absolute path is allowed
        // ("/x", never "//host", "/\\host" or a scheme), so a crafted link cannot send the user elsewhere.
        const isInAppPath =
            redirectUrl !== null &&
            /^\/(?![/\\])/.test(redirectUrl) &&
            !/[\t\r\n]/.test(redirectUrl)

        navigatorRef.current?.navigate(
            isInAppPath ? redirectUrl : appConfig.authenticatedEntryPath,
        )
    }

    const handleSignOut = () => {
        // Fire first — while the outgoing token/scope are still readable —
        // so registered scoped caches drop before teardown begins.
        emitSessionLifecycleEvent({ type: 'sign-out' })
        tokenProvider.clearToken()
        setIsAuthenticated(false)
        // setUser merges — passing {} is a no-op and leaves the previous
        // user's authority/email stale. Reset every field explicitly so a
        // different account signing in on the same tab doesn't briefly
        // inherit the last session's authority.
        setUser({
            userId: null,
            avatar: null,
            userName: null,
            email: null,
            authority: [],
            workspaceId: null,
            mustChangeCredentials: false,
            mustChangePassword: false,
            supportSession: false,
            supportSessionEndsAt: null,
        })
        setSessionSignedIn(false)
    }

    // The Api client calls this when a background refresh-and-retry ultimately
    // fails (e.g. the access token expired mid-session on some other page).
    // Without this wired up, that failure was silent — the app just left
    // whatever component was mid-request hanging on a rejected promise.
    // Per the session rules: "the session is dead — clear state, redirect to login."
    useEffect(() => {
        setUnauthorizedRedirect(() => {
            handleSignOut()
            navigatorRef.current?.navigate(appConfig.unAuthenticatedEntryPath)
        })
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [])

    // Mid-session workspace changes detected by the HTTP client:
    // - workspace-access-revoked: the refresh already landed the session in a
    //   different workspace — push the new claims into the session store so
    //   authority/workspaceId reflect it (the switcher keys its reload off
    //   user.workspaceId; it also toasts the transition itself).
    // - no-usable-workspace: the refresh said the user has no membership left;
    //   the generic redirect above signs them out — this just explains why.
    useEffect(() => {
        return onWorkspaceSessionEvent((event) => {
            if (event.type === 'workspace-access-revoked') {
                const token = tokenProvider.getToken()
                if (token) setUser(deriveUserFields(token))
                // The scope changed in place — no reload to flush module
                // state — so workspace-scoped caches must drop here.
                emitSessionLifecycleEvent({ type: 'workspace-changed' })
            }
            if (event.type === 'no-usable-workspace') {
                toast.push(
                    <Notification
                        title="You're no longer a member of any workspace. Contact your administrator."
                        type="danger"
                        duration={8000}
                    />,
                    { placement: 'top-center' },
                )
            }
        })
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [])

    // Boot sequence: read the public feature flags and try to silently
    // restore a session via the refresh cookie (the in-memory token doesn't
    // survive a page reload, but the HttpOnly cookie does). Both are
    // independent — one failing must not block the other.
    useEffect(() => {
        let cancelled = false

        apiGetAppSettings()
            .then((res) => {
                if (!cancelled && res.data) setSettings(res.data)
            })
            .catch(() => undefined)

        // Goes through the Api client's shared refreshAccessToken() — NOT a
        // standalone call — so React StrictMode's double-invoked effects (or
        // any other concurrent caller) share one in-flight refresh instead of
        // firing two real requests and getting the second one rejected.
        apiClient
            .refreshAccessToken()
            .then((accessToken) => {
                if (cancelled) return
                if (accessToken) {
                    const fields = deriveUserFields(accessToken)
                    setIsAuthenticated(true)
                    setSessionSignedIn(true)
                    setUser(fields)
                    // Flagged sessions may only call the credentials endpoint —
                    // the profile fetch 403s until the flag clears.
                    if (
                        !fields.mustChangeCredentials &&
                        !fields.mustChangePassword
                    )
                        loadUserName()
                }
            })
            .catch(() => undefined)
            .finally(() => {
                if (!cancelled) setIsInitializing(false)
            })

        return () => {
            cancelled = true
        }
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [])

    // Shared by a straight sign-in success and by completeMfaSignIn (the
    // challenge branch below) — both end up with the same access token and
    // need the same session bootstrap.
    const applySignInSuccess = (
        accessToken: string,
        email?: string,
        targetPath?: string,
    ) => {
        // Drop the previous session's scoped caches before the incoming
        // token lands — a stale cache must never serve the new session.
        emitSessionLifecycleEvent({ type: 'sign-in' })
        tokenProvider.setToken(accessToken)
        const fields = deriveUserFields(accessToken)
        setIsAuthenticated(true)
        setSessionSignedIn(true)
        setUser({ email, ...fields })
        // Flagged sessions may only call the credentials endpoint —
        // the profile fetch 403s until the flag clears.
        if (!fields.mustChangeCredentials && !fields.mustChangePassword)
            loadUserName()
        if (targetPath) {
            navigatorRef.current?.navigate(targetPath)
        } else {
            redirect()
        }
    }

    // S6: swap the in-memory token for a support-session token WITHOUT a page reload — a reload
    // would restore the person's own session through the refresh cookie and end the support
    // session at once. Same bootstrap as a sign-in (scoped caches dropped, user rebuilt from
    // the claims), then into the app.
    const startSupportSession = (accessToken: string) => {
        applySignInSuccess(accessToken, undefined, '/')
    }

    // Leaves the support session: the person's own refresh cookie is untouched by the support
    // token, so a silent refresh returns their own (non-support) session.
    const endSupportSession = async () => {
        const own = await apiClient.refreshAccessToken()
        if (!own) {
            navigatorRef.current?.navigate(appConfig.unAuthenticatedEntryPath)
            return
        }
        applySignInSuccess(own, undefined, '/platform')
    }

    const completeMfaSignIn = (accessToken: string, email?: string) => {
        applySignInSuccess(accessToken, email)
    }

    // Called by the force-change screen after the credentials were rotated:
    // the current access token still carries must_change_credentials until the
    // next refresh, so mint a clean one here instead of making the user wait.
    const completeCredentialsChange = async () => {
        const accessToken = await apiClient.refreshAccessToken()
        if (!accessToken) {
            // Refresh failed — the session is already being torn down by the
            // client's unauthorized redirect; just get off this screen.
            navigatorRef.current?.navigate(appConfig.unAuthenticatedEntryPath)
            return
        }
        setUser(deriveUserFields(accessToken))
        loadUserName()
        navigatorRef.current?.navigate(appConfig.authenticatedEntryPath)
    }

    // Shared by the password and the Google sign-in: both answer either an MFA
    // challenge (detour to /mfa-verify) or an access token.
    const finishSignIn = (
        result: SignInResult,
        identifier: string | undefined,
    ): { status: 'success' | 'mfa_required'; message: string } => {
        if (isMfaChallenge(result)) {
            // Hand off to the dedicated challenge screen — it needs the
            // challenge token/channels, not a session, so this isn't a
            // sign-in failure or success, just a detour.
            navigatorRef.current?.navigate('/mfa-verify', {
                state: {
                    challengeToken: result.mfaChallengeToken,
                    availableChannels: result.availableChannels,
                    preferredChannel: result.preferredChannel,
                    email: identifier,
                },
            })
            return { status: 'mfa_required', message: '' }
        }

        applySignInSuccess(
            result.accessToken,
            identifier,
            result.mustChangeCredentials
                ? '/force-change-credentials'
                : result.mustChangePassword
                  ? '/force-change-password'
                  : undefined,
        )
        return { status: 'success', message: '' }
    }

    /** The human-readable text of a caught value, if it has any. */
    const errorText = (errors: unknown): string | undefined => {
        if (errors instanceof Error) return errors.message || errors.toString()
        return typeof errors === 'string' && errors ? errors : undefined
    }

    const signInFailure = (errors: unknown, google: boolean) => {
        if (errors instanceof UnauthorizedError) {
            // A rejected login is the response itself, not a dead
            // session — never sign out or redirect from here. Branch on
            // the backend code, not the message text.
            return {
                status: 'failed' as const,
                message:
                    errors.code === 'Auth.InvalidCredentials' || !errors.message
                        ? i18n.t('signIn.invalidCredentials')
                        : errors.message,
            }
        }
        if (errors instanceof NetworkError) {
            return {
                status: 'failed' as const,
                message:
                    'Unable to connect. Please check your connection and try again.',
            }
        }
        if (errors instanceof TooManyRequestsError) {
            return {
                status: 'failed' as const,
                message:
                    'Too many attempts — please wait a minute before trying again.',
            }
        }
        return {
            status: 'failed' as const,
            message:
                errorText(errors) ||
                (google
                    ? 'Unable to sign in with Google'
                    : 'Unable to sign in'),
        }
    }

    const signIn = async (values: SignInCredential): AuthResult => {
        try {
            const resp = await apiSignIn(values)
            if (!resp.data) {
                return { status: 'failed', message: 'Unable to sign in' }
            }
            return finishSignIn(resp.data, values.identifier)
        } catch (errors) {
            return signInFailure(errors, false)
        }
    }

    const signInWithGoogle = async (
        idToken: string,
        nonce: string,
    ): AuthResult => {
        try {
            const resp = await apiSignInWithGoogle(idToken, nonce)
            if (!resp.data) {
                return {
                    status: 'failed',
                    message: 'Unable to sign in with Google',
                }
            }
            return finishSignIn(resp.data, undefined)
        } catch (errors) {
            return signInFailure(errors, true)
        }
    }

    const signUp = async (values: SignUpCredential): AuthResult => {
        try {
            await apiSignUp(values)
            // Registering does not sign the user in (no token is returned) —
            // send them to sign in themselves.
            navigatorRef.current?.navigate(appConfig.unAuthenticatedEntryPath)
            return {
                status: 'success',
                message: 'Account created — please sign in.',
            }
        } catch (errors) {
            if (errors instanceof TooManyRequestsError) {
                return {
                    status: 'failed',
                    message:
                        'Too many attempts — please wait a minute before trying again.',
                }
            }
            return {
                status: 'failed',
                message: errorText(errors) || 'Unable to sign up',
            }
        }
    }

    const signOut = async () => {
        try {
            await apiSignOut()
        } finally {
            handleSignOut()
            navigatorRef.current?.navigate('/')
        }
    }

    // Same teardown as signOut (the server logout clears the refresh cookie, then token, store and caches are cleared)
    // but the route does not change, so the no-access screen stays on screen.
    const signOutInPlace = async () => {
        try {
            await apiSignOut()
        } finally {
            handleSignOut()
        }
    }

    if (isInitializing) {
        return (
            <div className="flex items-center justify-center h-screen w-full">
                <Spinner size={40} />
            </div>
        )
    }

    return (
        <AuthContext.Provider
            value={{
                authenticated: isAuthenticated,
                isInitializing,
                settings,
                user,
                signIn,
                signInWithGoogle,
                signUp,
                signOut,
                signOutInPlace,
                completeMfaSignIn,
                completeCredentialsChange,
                startSupportSession,
                endSupportSession,
            }}
        >
            {children}
            <IsolatedNavigator ref={navigatorRef} />
        </AuthContext.Provider>
    )
}

export default AuthProvider
