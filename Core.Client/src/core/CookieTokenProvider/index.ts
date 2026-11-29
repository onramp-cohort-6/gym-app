import Cookies from 'js-cookie'
import TokenProvider from '../interfaces/TokenProvider'

const TOKEN_KEY = 'auth_token'

export class CookieTokenProvider implements TokenProvider {
    private readonly onUnauthorizedCallback?: () => void

    constructor(onUnauthorizedCallback?: () => void) {
        this.onUnauthorizedCallback = onUnauthorizedCallback
    }

    getToken(): string | null {
        return Cookies.get(TOKEN_KEY) || null
    }

    setToken(token: string | null): void {
        if (token) {
            Cookies.set(TOKEN_KEY, token)
        } else {
            Cookies.remove(TOKEN_KEY)
        }
    }

    clearToken(): void {
        Cookies.remove(TOKEN_KEY)
    }

    onUnauthorized(): void {
        this.clearToken()
        this.onUnauthorizedCallback?.()
    }
}
