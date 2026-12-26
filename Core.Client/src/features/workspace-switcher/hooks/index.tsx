import { useEffect, useState } from 'react'
import { switchWorkspaceSession } from '@/auth/switchWorkspaceSession'
import { onWorkspaceSessionEvent } from '@/infrastructure/http/client/ApiClient'
import toast from '@/kit/ui/toast'
import Notification from '@/kit/ui/Notification'
import { useSessionUser } from '@/store/authStore'
import { useMePolicy } from '@/hooks/useMePolicy'
import { FEATURE_KEYS } from '@/configs/featureKeys'
import { apiGetMyWorkspaces } from '@/infrastructure/api/workspaceApi'
import type { WorkspaceMembership } from '@/infrastructure/api/workspaceApi'
import type { WorkspaceSwitcherState } from '../interfaces'

export default function useWorkspaceSwitcher(): WorkspaceSwitcherState {
    const [workspaces, setWorkspaces] = useState<WorkspaceMembership[]>([])
    const [switching, setSwitching] = useState(false)
    const [addMemberOpen, setAddMemberOpen] = useState(false)
    const { isFeatureEnabled } = useMePolicy()
    const isSuperAdmin = useSessionUser(
        (state) => state.user.authority?.includes('super_admin') ?? false,
    )

    // AuthProvider's boot-time silent refresh and this component's own mount can race — this
    // component may fire its request before the refresh has replaced tokenProvider's in-memory
    // token, getting back stale/wrong data with no error to catch. `workspaceId` (the token's own
    // workspace claim) only settles to its real value once setUser runs after a real token —
    // and unlike `userId`, it changes on every switch too, not just a fresh login — so keying the
    // fetch on it re-fetches once the scope is actually current, self-correcting the race instead
    // of racing it.
    const workspaceId = useSessionUser((state) => state.user.workspaceId)

    const loadWorkspaces = () => {
        apiGetMyWorkspaces()
            .then((res) => setWorkspaces(res.data ?? []))
            .catch(() => undefined)
    }

    useEffect(() => {
        if (!workspaceId) return
        loadWorkspaces()
    }, [workspaceId])

    // Session-workspace events from the HTTP client: a revoked access 401
    // that refreshed into another workspace gets a toast naming both ends
    // (the stale list still holds the old name); any membership change
    // elsewhere (e.g. a workspace just created) refetches the list.
    useEffect(() => {
        return onWorkspaceSessionEvent((event) => {
            if (event.type === 'workspace-memberships-changed') {
                loadWorkspaces()
                return
            }
            if (event.type !== 'workspace-access-revoked') return
            const previousName = workspaces.find(
                (w) => w.workspaceId === event.previousWorkspaceId,
            )?.workspaceName
            apiGetMyWorkspaces()
                .then((res) => {
                    const list = res.data ?? []
                    setWorkspaces(list)
                    const newName = list.find((w) => w.isCurrent)?.workspaceName
                    toast.push(
                        <Notification
                            title={`You no longer have access to ${previousName ?? 'your previous workspace'}. Switched to ${newName ?? 'another workspace'}.`}
                            type="warning"
                            duration={6000}
                        />,
                        { placement: 'top-center' },
                    )
                })
                .catch(() => undefined)
        })
    }, [workspaces])

    const current = workspaces.find((w) => w.isCurrent) ?? workspaces[0] ?? null

    // The list of organisations to switch between needs the workspaceSwitcher feature and more than one
    // organisation. "Add or invite" and "Create new workspace" follow their own features, so a user with a
    // single organisation still reaches them. With nothing to offer the control is not shown at all.
    const canSwitch =
        workspaces.length > 1 &&
        isFeatureEnabled(FEATURE_KEYS.workspaceSwitcher)
    const canInvite =
        !!current &&
        current.roleLevel <= 1 &&
        isFeatureEnabled(FEATURE_KEYS.inviteByEmail)
    // Only the platform admin creates gyms (M1.20-D), and only while the workspaceCreation feature is on.
    const canCreate =
        isSuperAdmin && isFeatureEnabled(FEATURE_KEYS.workspaceCreation)

    const handleSwitch = async (workspaceId: string) => {
        const target = workspaces.find((w) => w.workspaceId === workspaceId)
        if (
            workspaceId === current?.workspaceId ||
            switching ||
            !target?.isWorkspaceActive
        )
            return
        setSwitching(true)
        try {
            if (await switchWorkspaceSession(workspaceId)) {
                window.location.href = '/'
            }
        } catch {
            setSwitching(false)
        }
    }

    return {
        workspaces,
        current,
        addMemberOpen,
        setAddMemberOpen,
        canSwitch,
        canInvite,
        canCreate,
        loadWorkspaces,
        handleSwitch,
    }
}
