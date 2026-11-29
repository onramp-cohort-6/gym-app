import TokenProvider from '../interfaces/TokenProvider'

/**
 * Holds the access token in a plain in-memory variable only.
 *
 * Deliberately never touches localStorage/sessionStorage/cookies for the
 * access token — it must die when the tab closes. The refresh token is a
 * separate, server-set HttpOnly cookie this app never reads directly.
 */
export class MemoryTokenProvider implements TokenProvider {
    private token: string | null = null
    private readonly onUnauthorizedCallback?: () => void

    constructor(onUnauthorizedCallback?: () => void) {
        this.onUnauthorizedCallback = onUnauthorizedCallback
    }

    getToken(): string | null {
        return this.token
    }

    setToken(token: string | null): void {
        this.token = token
    }

    clearToken(): void {
        this.token = null
    }

    onUnauthorized(): void {
        this.clearToken()
        this.onUnauthorizedCallback?.()
    }
}
