import { useSessionUser } from '@/store/authStore'
import {
    PERMISSION,
    PLATFORM_ADMIN_AUTHORITY,
} from '@/domain/constants/permissions.constant'

/**
 * True when the session may open the staff dashboard: it holds `dashboard.access`, or it is a platform admin
 * (who holds every permission, so the check never depends on the server catalog being deployed first).
 * Pure so route guards and layouts share one rule.
 */
export function hasDashboardAccess(authority: string[] | undefined): boolean {
    if (!authority) return false
    return (
        authority.includes(PLATFORM_ADMIN_AUTHORITY) ||
        authority.includes(PERMISSION.dashboardAccess)
    )
}

/**
 * Reads the caller permissions from the session user, which is rebuilt from the access token on every sign-in,
 * silent refresh (page reload) and workspace change. No request is made, so there is no loading state: the answer
 * is known in the same render the session becomes authenticated. It is a hint; the API gate is the truth.
 */
export function useDashboardAccess(): boolean {
    const authority = useSessionUser((state) => state.user.authority)
    return hasDashboardAccess(authority)
}
