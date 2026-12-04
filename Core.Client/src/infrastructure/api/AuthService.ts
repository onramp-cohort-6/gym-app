import endpointConfig from '@/configs/endpoint.config'
import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'
import type {
    SignInCredential,
    SignUpCredential,
    ForgotPassword,
    ResetPassword,
    SignInResult,
    SignUpResponse,
} from '@/@types/auth'

export async function apiSignIn(data: SignInCredential) {
    const raw = await apiClient.post<SignInResult>(endpointConfig.signIn, data)
    return handleResponse<ApiResponse<SignInResult>>(raw)
}

/**
 * Google sign-in: the ID token from Google Identity Services and the nonce the page gave Google for it (the backend
 * refuses a token whose nonce claim differs). Answers like `apiSignIn` (token or MFA challenge).
 */
export async function apiSignInWithGoogle(idToken: string, nonce: string) {
    const raw = await apiClient.post<SignInResult>(
        endpointConfig.signInWithGoogle,
        { idToken, nonce },
    )
    return handleResponse<ApiResponse<SignInResult>>(raw)
}

/** Creates the account only — does not sign the user in (no token is returned). */
export async function apiSignUp(data: SignUpCredential) {
    const raw = await apiClient.post<SignUpResponse>(
        endpointConfig.signUp,
        data,
    )
    return handleResponse<ApiResponse<SignUpResponse>>(raw)
}

export async function apiSignOut() {
    // The backend's command model binding rejects a truly empty request body
    // ("A non-empty request body is required.") — send `{}` even though there's
    // nothing meaningful to say. Confirmed against the real backend.
    const raw = await apiClient.post<void>(endpointConfig.signOut, {})
    return handleResponse<ApiResponse<void>>(raw)
}

// No standalone apiRefreshToken() export on purpose — every refresh must go
// through apiClient.refreshAccessToken() (see ApiClient/index.ts) so
// concurrent callers share one in-flight request instead of each firing a
// real POST /auth/refresh. The backend's refresh tokens are single-use; two
// real calls means the second gets rejected and can revoke the session.

export async function apiForgotPassword<T>(data: ForgotPassword) {
    const raw = await apiClient.post<T>(endpointConfig.forgotPassword, data)
    return handleResponse<ApiResponse<T>>(raw)
}

export async function apiResetPassword<T>(data: ResetPassword) {
    const raw = await apiClient.post<T>(endpointConfig.resetPassword, data)
    return handleResponse<ApiResponse<T>>(raw)
}
