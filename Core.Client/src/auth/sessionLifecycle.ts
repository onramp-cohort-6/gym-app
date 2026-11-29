/**
 * Session-lifecycle events {@link AuthProvider} emits at the exact boundaries
 * where user- or workspace-scoped caches must be dropped so one session's
 * data can never leak into the next.
 *
 * This is the extension point for downstream (product) caches: register a
 * reset via {@link onSessionLifecycleEvent} at module scope next to the cache
 * it clears — AuthProvider stays product-agnostic and never imports
 * product-specific `resetXCaches()` helpers itself. (See notificationStore
 * for the starter's own consumer.)
 */
import { useSyncExternalStore } from 'react'

export type SessionLifecycleEvent =
    | {
          /** A new session is being applied — fires before the incoming
           * token/user are stored, so a stale cache can never serve it. */
          type: 'sign-in'
      }
    | {
          /** The session is being torn down (explicit sign-out, a failed
           * sign-in that fell back to handleSignOut, or the client's
           * dead-session unauthorized redirect) — fires before token/user
           * clear. */
          type: 'sign-out'
      }
    | {
          /** The session's workspace, authority, or identity changed in
           * place: a refresh minted a token with different claims. Every
           * emission is followed by exactly one scope reload, so mounted
           * old-scope page state cannot linger. Deliberate switches don't
           * need this — the switcher hard-reloads. */
          type: 'workspace-changed'
      }

type SessionLifecycleListener = (event: SessionLifecycleEvent) => void

const sessionLifecycleListeners = new Set<SessionLifecycleListener>()

/**
 * The session-scope epoch: a monotonic counter bumped at every emitted
 * boundary (sign-in, sign-out, workspace-changed). Readers capture it
 * before an async write and apply only while it's current, so a response
 * issued under an old scope can never repopulate state after the
 * transition.
 */
let scopeEpoch = 0

export function getScopeEpoch(): number {
    return scopeEpoch
}

export function bumpScopeEpoch(): void {
    scopeEpoch += 1
}

/** React binding for the scope epoch — re-renders the consumer once per
 *  session boundary (the emit bumps the epoch before listeners run, so the
 *  snapshot read at render time is always current). */
export function useScopeEpoch(): number {
    return useSyncExternalStore(onSessionLifecycleEvent, getScopeEpoch)
}

/** Subscribe a cache-reset (or similar) to session boundaries.
 *  Returns an unsubscribe function — same convention as
 *  `onWorkspaceSessionEvent` in the API client.
 *
 *  The reset MUST be synchronous: AuthProvider emits the boundary and then
 *  immediately applies or clears the session — it does not await listeners.
 *  A listener returning a Promise is tolerated (its rejection is logged and
 *  cannot break the transition) but is NOT part of the ordering guarantee:
 *  only work before its first `await` is protected — everything after races
 *  the next session. These caches are in-memory structures; a reset that
 *  needs the network is not a cache drop and does not belong here. */
export function onSessionLifecycleEvent(
    listener: SessionLifecycleListener,
): () => void {
    sessionLifecycleListeners.add(listener)
    return () => {
        sessionLifecycleListeners.delete(listener)
    }
}

/** AuthProvider-internal: emit a lifecycle boundary. A listener that throws
 *  must never block sign-in/sign-out itself — a failed cache reset is not
 *  worth killing the session transition. Promise-returning listeners get a
 *  warning (they are outside the ordering contract) and their rejections are
 *  logged so they cannot surface as unhandled. */
export function emitSessionLifecycleEvent(event: SessionLifecycleEvent): void {
    bumpScopeEpoch()
    sessionLifecycleListeners.forEach((listener) => {
        try {
            const result = listener(event) as unknown
            if (result instanceof Promise) {
                console.warn(
                    '[sessionLifecycle] listener returned a Promise — async resets are outside the session-boundary ordering guarantee',
                )
                result.catch((error) =>
                    console.error(
                        '[sessionLifecycle] listener rejected',
                        error,
                    ),
                )
            }
        } catch (error) {
            console.error('[sessionLifecycle] listener failed', error)
        }
    })
}
