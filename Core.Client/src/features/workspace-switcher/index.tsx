import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import Dropdown from '@/kit/ui/Dropdown'
import Tag from '@/kit/ui/Tag'
import {
    PiBuildingsDuotone,
    PiCheckBold,
    PiUserPlusDuotone,
    PiPlusCircleDuotone,
} from 'react-icons/pi'
import { tokenProvider } from '@/core'
import { onWorkspaceSessionEvent } from '@/infrastructure/http/client/ApiClient'
import toast from '@/kit/ui/toast'
import Notification from '@/kit/ui/Notification'
import { useSessionUser } from '@/store/authStore'
import { useMePolicy } from '@/hooks/useMePolicy'
import { FEATURE_KEYS } from '@/configs/featureKeys'
import {
    apiGetMyWorkspaces,
    apiSwitchWorkspace,
} from '@/infrastructure/api/workspaceApi'
import AddMemberDialog from './AddMemberDialog'
import type { WorkspaceMembership } from '@/infrastructure/api/workspaceApi'

/**
 * Phase 19 workspace switcher (Notion/Postman-style) — every workspace the signed-in identity
 * belongs to, with the active one checked. Switching mints a token scoped to the chosen
 * workspace over the existing refresh-token session (see `apiSwitchWorkspace`), then hard-reloads
 * so every already-loaded screen re-evaluates against the new role/permissions rather than trying
 * to patch a dozen different stores in place.
 *
 * The list of workspaces to switch between shows only with the `workspaceSwitcher` feature on and more than
 * one workspace. "Add or invite" (`inviteByEmail`) and "Create new workspace" (`workspaceCreation`) follow
 * their own features, so they stay reachable with a single workspace; with nothing to offer the control hides.
 */
const WorkspaceSwitcher = () => {
    const [workspaces, setWorkspaces] = useState<WorkspaceMembership[]>([])
    const [switching, setSwitching] = useState(false)
    const [addMemberOpen, setAddMemberOpen] = useState(false)
    const { isFeatureEnabled } = useMePolicy()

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

    if (workspaces.length === 0) return null

    const current = workspaces.find((w) => w.isCurrent) ?? workspaces[0]

    // The list of organisations to switch between needs the workspaceSwitcher feature and more than one
    // organisation. "Add or invite" and "Create new workspace" follow their own features, so a user with a
    // single organisation still reaches them. With nothing to offer the control is not shown at all.
    const canSwitch =
        workspaces.length > 1 &&
        isFeatureEnabled(FEATURE_KEYS.workspaceSwitcher)
    const canInvite =
        current.roleLevel <= 1 && isFeatureEnabled(FEATURE_KEYS.inviteByEmail)
    const canCreate = isFeatureEnabled(FEATURE_KEYS.workspaceCreation)
    if (!canSwitch && !canInvite && !canCreate) return null

    const handleSwitch = async (workspaceId: string) => {
        const target = workspaces.find((w) => w.workspaceId === workspaceId)
        if (
            workspaceId === current.workspaceId ||
            switching ||
            !target?.isWorkspaceActive
        )
            return
        setSwitching(true)
        try {
            const res = await apiSwitchWorkspace(workspaceId)
            if (res.data?.accessToken) {
                tokenProvider.setToken(res.data.accessToken)
                window.location.href = '/'
            }
        } catch {
            setSwitching(false)
        }
    }

    return (
        <>
            <Dropdown
                renderTitle={
                    <div
                        className="inline-flex items-center gap-2 px-3 py-2 rounded-lg hover:bg-gray-100 dark:hover:bg-gray-700 cursor-pointer"
                        role="button"
                    >
                        {current.logoUrl ? (
                            <img
                                src={current.logoUrl}
                                alt=""
                                className="w-5 h-5 rounded object-contain"
                            />
                        ) : (
                            <PiBuildingsDuotone className="text-lg" />
                        )}
                        <span className="font-semibold text-sm hidden md:inline">
                            {current.displayName || current.workspaceName}
                        </span>
                    </div>
                }
            >
                {canSwitch && (
                    <Dropdown.Item variant="header">
                        Switch workspace
                    </Dropdown.Item>
                )}
                {canSwitch &&
                    workspaces.map((w) => (
                        <Dropdown.Item
                            key={w.workspaceId}
                            eventKey={w.workspaceId}
                            disabled={!w.isWorkspaceActive}
                            onClick={() => void handleSwitch(w.workspaceId)}
                        >
                            <div className="flex items-center justify-between w-full gap-3">
                                <div className="flex flex-col">
                                    <span className="font-medium">
                                        {w.displayName || w.workspaceName}
                                    </span>
                                    <div className="flex gap-1">
                                        <Tag className="w-fit text-xs">
                                            {w.roleName}
                                        </Tag>
                                        {!w.isWorkspaceActive && (
                                            <Tag className="w-fit text-xs bg-red-100 text-red-700">
                                                Suspended
                                            </Tag>
                                        )}
                                    </div>
                                </div>
                                {w.isCurrent && (
                                    <PiCheckBold className="text-primary" />
                                )}
                            </div>
                        </Dropdown.Item>
                    ))}
                {canInvite && (
                    <Dropdown.Item
                        eventKey="add-member"
                        onClick={() => setAddMemberOpen(true)}
                    >
                        <div className="flex items-center gap-2">
                            <PiUserPlusDuotone />
                            <span>
                                Add or invite to {current.workspaceName}
                            </span>
                        </div>
                    </Dropdown.Item>
                )}
                {canInvite && canCreate && <Dropdown.Item variant="divider" />}
                {canCreate && (
                    <Dropdown.Item eventKey="create-workspace" className="px-0">
                        <Link
                            className="flex h-full w-full px-2 items-center gap-2"
                            to="/workspaces/new"
                        >
                            <PiPlusCircleDuotone />
                            <span>Create new workspace</span>
                        </Link>
                    </Dropdown.Item>
                )}
            </Dropdown>
            <AddMemberDialog
                open={addMemberOpen}
                workspaceId={current.workspaceId}
                workspaceName={current.workspaceName}
                onClose={() => setAddMemberOpen(false)}
                onAdded={loadWorkspaces}
            />
        </>
    )
}

export default WorkspaceSwitcher
