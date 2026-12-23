import { emitSessionLifecycleEvent } from './sessionLifecycle'
import { useSessionUser } from '@/store/authStore'
import type { User } from '@/@types/auth'

/** How a freshly minted token's claims relate to the session the app
 *  currently believes:
 *  - 'none'     — identical claims; nothing to do.
 *  - 'drift'    — persisted session fields are missing or only
 *                 `mustChangeCredentials`/`mustChangePassword` changed; silent `setUser`, no
 *                 epoch bump and no reload.
 *  - 'scope'    — `workspace_id` changed while the baseline had a scope,
 *                 or an existing authority field changed — boundary + reload.
 *  - 'identity' — the baseline has a non-empty `userId` and the token's
 *                 `sub` is someone else — or the token carries no `sub` —
 *                 boundary + reload, and never a `/auth/logout` call. */
export type RefreshedScopeKind = 'none' | 'drift' | 'scope' | 'identity'

type ExtractedClaims = {
    userId: string
    authority: string[]
    workspaceId: string | null
    mustChangeCredentials: boolean
    mustChangePassword: boolean
    supportSession: boolean
    supportSessionEndsAt: number | null
}

export function decodeJwt(token: string): Record<string, unknown> {
    try {
        const payload = token.split('.')[1]
        return JSON.parse(
            atob(payload.replace(/-/g, '+').replace(/_/g, '/')),
        ) as Record<string, unknown>
    } catch {
        return {}
    }
}

export function extractUserFromJwt(accessToken: string): ExtractedClaims {
    const claims = decodeJwt(accessToken)
    const permissions = Array.isArray(claims['permission'])
        ? (claims['permission'] as string[])
        : []
    const isPlatformAdmin = claims['platform_admin'] === 'true'
    return {
        userId: typeof claims['sub'] === 'string' ? claims['sub'] : '',
        authority: isPlatformAdmin
            ? [...permissions, 'super_admin']
            : permissions,
        workspaceId:
            typeof claims['workspace_id'] === 'string'
                ? claims['workspace_id']
                : null,
        mustChangeCredentials: claims['must_change_credentials'] === 'true',
        mustChangePassword: claims['must_change_password'] === 'true',
        supportSession: claims['support_session'] === 'true',
        supportSessionEndsAt:
            claims['support_session'] === 'true' &&
            typeof claims['exp'] === 'number'
                ? claims['exp']
                : null,
    }
}

function sameAuthority(a: string[], b: string[]): boolean {
    if (a.length !== b.length) return false
    const set = new Set(a)
    return b.every((permission) => set.has(permission))
}

/** The single classification rule — used by BOTH the pure
 *  {@link classifyToken} and the effectful
 *  {@link applyRefreshedScopeClaims}, so the two can never disagree. */
function classifyAgainst(
    user: User,
    next: ExtractedClaims,
): RefreshedScopeKind {
    // Identity: the stored session knows WHO it belongs to and the token
    // is anyone else — including a sub-less token (next.userId === '').
    if (user.userId && user.userId !== next.userId) return 'identity'

    const baseScope = user.workspaceId ?? null
    const nextScope = next.workspaceId
    // An authority field that EXISTS and differs is a boundary; a baseline
    // with NO authority field is missing data (drift), not a demotion.
    const authorityChanged =
        user.authority !== undefined &&
        !sameAuthority(user.authority, next.authority)
    if (authorityChanged || (baseScope !== null && baseScope !== nextScope)) {
        return 'scope'
    }

    const fieldDrift =
        (user.userId ?? '') !== next.userId ||
        (user.workspaceId ?? null) !== next.workspaceId ||
        user.authority === undefined ||
        (user.mustChangeCredentials ?? false) !== next.mustChangeCredentials ||
        (user.mustChangePassword ?? false) !== next.mustChangePassword ||
        (user.supportSession ?? false) !== next.supportSession
    return fieldDrift ? 'drift' : 'none'
}

/** Read-only classification of a candidate token against the live session —
 *  NO side effects (no emit, no setUser). ApiClient consults it when the
 *  provider token changed underneath an in-flight 401 so an old-scope
 *  request is never replayed under a new scope. */
export function classifyToken(accessToken: string): RefreshedScopeKind {
    const { session, user } = useSessionUser.getState()
    if (!session.signedIn) return 'none'
    return classifyAgainst(user, extractUserFromJwt(accessToken))
}

/** Applies the refresh-minted claims to the live session. On 'scope' or
 *  'identity' it emits 'workspace-changed' — bumping the epoch and dropping
 *  scoped caches synchronously — then writes the new claims. 'drift' only
 *  repairs persisted fields in place. */
export function applyRefreshedScopeClaims(
    accessToken: string,
): RefreshedScopeKind {
    const { session, user, setUser } = useSessionUser.getState()
    if (!session.signedIn) return 'none'

    const next = extractUserFromJwt(accessToken)
    const kind = classifyAgainst(user, next)

    if (kind === 'scope' || kind === 'identity') {
        emitSessionLifecycleEvent({ type: 'workspace-changed' })
    }
    if (kind !== 'none') {
        setUser({
            userId: next.userId,
            authority: next.authority,
            workspaceId: next.workspaceId,
            mustChangeCredentials: next.mustChangeCredentials,
            mustChangePassword: next.mustChangePassword,
            supportSession: next.supportSession,
            supportSessionEndsAt: next.supportSessionEndsAt,
            // On an identity switch the previous user's profile fields must
            // not survive the merge if navigation is interrupted.
            ...(kind === 'identity' && {
                avatar: null,
                userName: null,
                email: null,
            }),
        })
    }
    return kind
}
