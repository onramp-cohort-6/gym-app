import type { HubConnection, IRetryPolicy } from '@microsoft/signalr'
import { tokenProvider } from '@/core'
import { decodeJwt } from '@/auth/sessionScope'
import { apiGetUnreadCount } from '@/infrastructure/api/notificationApi'

const RETRY_DELAYS_MS = [1_000, 2_000, 5_000, 10_000, 30_000]

/** Up to 20% extra, so a server restart does not bring every client back in
 *  the same second. */
function hubRetryDelay(attempt: number): number {
    const base = RETRY_DELAYS_MS[Math.min(attempt, RETRY_DELAYS_MS.length - 1)]
    return base + Math.random() * base * 0.2
}

/** Never gives up: the library's default stops after four attempts, which
 *  left a tab without live events after about 40 seconds offline. */
export const hubRetryPolicy: IRetryPolicy = {
    nextRetryDelayInMilliseconds: ({ previousRetryCount }) =>
        hubRetryDelay(previousRetryCount),
}

/**
 * `withAutomaticReconnect` covers a drop, not a failed first connect, so the
 * first connect is retried here. `onLateConnect` runs when it succeeds only
 * after a retry: events sent in the meantime were missed. Returns a cancel
 * function.
 */
export function startWithRetry(
    connection: HubConnection,
    onLateConnect: () => void,
): () => void {
    let cancelled = false
    let timer: number | undefined

    const attempt = (count: number) => {
        connection.start().then(
            () => {
                if (count > 0) onLateConnect()
            },
            () => {
                if (cancelled) return
                timer = window.setTimeout(
                    () => attempt(count + 1),
                    hubRetryDelay(count),
                )
            },
        )
    }
    attempt(0)

    return () => {
        cancelled = true
        window.clearTimeout(timer)
    }
}

/**
 * The token for a (re)connect. An expired one is renewed by an ordinary API
 * read, whose 401 handling refreshes it. `refreshAccessToken()` is not called
 * directly because it signs the user out on a network error, which is exactly
 * the state a reconnect runs in. Offline, the read throws and the connect is
 * retried.
 */
export async function hubAccessToken(): Promise<string> {
    const token = tokenProvider.getToken()
    if (!token) return ''
    const { exp } = decodeJwt(token)
    if (typeof exp === 'number' && exp * 1000 <= Date.now()) {
        await apiGetUnreadCount()
    }
    return tokenProvider.getToken() ?? ''
}
