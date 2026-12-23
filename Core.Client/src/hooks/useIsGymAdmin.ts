import useSWR from 'swr'
import { useSessionUser } from '@/store/authStore'
import { useScopeEpoch } from '@/auth/sessionLifecycle'
import { apiGetMyWorkspaces } from '@/infrastructure/api/workspaceApi'
import {
    PERMISSION,
    PLATFORM_ADMIN_AUTHORITY,
} from '@/domain/constants/permissions.constant'

/**
 * True for a platform admin and for an Admin (role level 1) of the session gym. No permission tells an
 * Admin from a Manager, so the level is read from the caller's own memberships, once per session and
 * workspace, and only for someone who holds `users.manage`. False while it loads or when it fails.
 */
export function useIsGymAdmin(): boolean {
    const signedIn = useSessionUser((state) => state.session.signedIn)
    const { userId, workspaceId, authority } = useSessionUser(
        (state) => state.user,
    )
    const epoch = useScopeEpoch()
    const isPlatformAdmin = !!authority?.includes(PLATFORM_ADMIN_AUTHORITY)
    const mayBeAdmin = !!authority?.includes(PERMISSION.usersManage)

    const { data } = useSWR(
        signedIn && userId && workspaceId && mayBeAdmin && !isPlatformAdmin
            ? ['is-gym-admin', userId, workspaceId, epoch]
            : null,
        async () => {
            const res = await apiGetMyWorkspaces()
            const current = res.data?.find((w) => w.isCurrent)
            return !!current && current.roleLevel <= 1
        },
        { revalidateIfStale: false, shouldRetryOnError: false },
    )

    return isPlatformAdmin || data === true
}
