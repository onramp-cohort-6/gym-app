import { Api } from '../ApiClient'
import { MemoryTokenProvider } from '../../../../core/MemoryTokenProvider'
import endpointConfig from '../../../../configs/endpoint.config'

let _redirectCallback: (() => void) | undefined

// Access token lives in memory only — never localStorage/sessionStorage/cookies.
// It dies when the tab closes, per the backend's session-handling rules.
export const tokenProvider = new MemoryTokenProvider(() => {
    _redirectCallback?.()
})

export const apiClient = new Api(
    import.meta.env.VITE_API_BASE_URL ?? '/api',
    tokenProvider,
    'en',
    endpointConfig.refreshToken,
)

export function setUnauthorizedRedirect(callback: () => void): void {
    _redirectCallback = callback
}
