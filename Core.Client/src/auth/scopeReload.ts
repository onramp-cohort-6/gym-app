import { onSessionLifecycleEvent } from './sessionLifecycle'
import appConfig from '@/configs/app.config'

/** sessionStorage key written the moment a scope reload is requested.
 *  sessionStorage survives `window.location.replace` within the same tab —
 *  that is what lets the post-reload boot recognize a reload that did not
 *  fix the boundary. */
const RELOAD_MARKER_KEY = 'starter.scopeReload.requestedAt'

/** A reload requested inside this window clearly did not fix the problem —
 *  requesting another would loop forever, so the session is torn down
 *  instead. */
const RELOAD_LOOP_GUARD_MS = 10_000

/** Set once a reload is requested in this page lifetime — navigation is
 *  imminent, so further requests in the same lifetime are redundant.
 *  Cleared when the session itself ends (see the subscription below): a
 *  dead session that signed back in in the SAME tab must be able to reload
 *  again. */
let reloadRequested = false

// Reset mechanism: this module owns the flag, so it subscribes to the
// lifecycle itself rather than sessionLifecycle reaching in. sign-in /
// sign-out both mean the page-equivalent session context ended — the
// single-flight flag must not outlive it. The sessionStorage marker is
// deliberately NOT cleared: it is the cross-reload loop guard.
onSessionLifecycleEvent((event) => {
    if (event.type === 'sign-in' || event.type === 'sign-out') {
        reloadRequested = false
    }
})

export type ScopeReloadDeps = {
    /** Navigation primitive — defaults to `window.location.replace`.
     *  Injectable so tests can substitute a spy. */
    replace?: (url: string) => void
    /** Dead-session teardown used by the loop-guard path — ApiClient passes
     *  `() => tokenProvider.onUnauthorized()`, which clears the token and
     *  triggers the local sign-in redirect. It must NEVER call
     *  `/auth/logout`: on an identity change that would revoke the other
     *  browser tab's still-valid session. */
    onUnauthorized: () => void
}

/** True between the moment a scope reload is requested and the flag being
 *  reset (session boundary or test seam). ApiClient uses it to fence NEW
 *  non-GET requests fired by old-scope UI while the reload is pending. */
export function isScopeReloadPending(): boolean {
    return reloadRequested
}

/** Order ONE app reload after a refresh-minted scope/identity transition:
 *  the epoch bump already fenced in-flight requests and the lifecycle event
 *  dropped scoped stores, but mounted component state still holds old-scope
 *  data — a full reload is the only airtight boundary for it.
 *
 *  Single-flight: repeat calls in the same page lifetime are no-ops.
 *  Loop guard: if sessionStorage says a reload was requested < 10 s ago, the
 *  last reload did not fix the boundary — tear the session down via
 *  `deps.onUnauthorized()` instead of reloading again. The flag is cleared
 *  after the teardown so a fresh sign-in in this tab can reload again. */
export function requestScopeReload(deps: ScopeReloadDeps): void {
    if (reloadRequested) return
    reloadRequested = true

    let lastRequestedAt = 0
    try {
        lastRequestedAt = Number(sessionStorage.getItem(RELOAD_MARKER_KEY) ?? 0)
    } catch {
        // Storage unavailable (privacy mode) — treat as no prior request.
    }
    if (
        lastRequestedAt > 0 &&
        Date.now() - lastRequestedAt < RELOAD_LOOP_GUARD_MS
    ) {
        deps.onUnauthorized()
        // The session is dead and the flag must not outlive it — the next
        // sign-in (this tab, same page lifetime) needs reloads to work.
        reloadRequested = false
        return
    }

    try {
        sessionStorage.setItem(RELOAD_MARKER_KEY, String(Date.now()))
    } catch {
        // Best-effort — reload still proceeds; the guard degrades only if
        // the boundary recurs within the window.
    }
    ;(deps.replace ?? ((url: string) => window.location.replace(url)))(
        appConfig.authenticatedEntryPath,
    )
}

/** Test-only seam — resets the single-flight flag between scenarios.
 *  Production code must never call this. */
export function resetScopeReloadForTesting(): void {
    reloadRequested = false
}
