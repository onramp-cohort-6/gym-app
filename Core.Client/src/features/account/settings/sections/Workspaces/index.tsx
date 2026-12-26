import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import Button from '@/kit/ui/Button'
import Tag from '@/kit/ui/Tag'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { showApiErrorToast as showErrorToast } from '@/utils/apiErrorToast'
import { tokenProvider } from '@/core'
import { useAuth } from '@/auth'
import { useMePolicy } from '@/hooks/useMePolicy'
import { FEATURE_KEYS } from '@/configs/featureKeys'
import {
    apiGetMyWorkspaces,
    apiSwitchWorkspace,
    apiLeaveWorkspace,
} from '@/infrastructure/api/workspaceApi'
import type { WorkspaceMembership } from '@/infrastructure/api/workspaceApi'
import ManageWorkspaceDrawer from './ManageWorkspaceDrawer'
import SuperAdminWorkspaces from '@/features/workspaces'
import {
    PiPlusCircleDuotone,
    PiGearDuotone,
    PiSignOutDuotone,
} from 'react-icons/pi'

/**
 * "I want the workspaces to be in the settings for all users and super admins" — every user's
 * own memberships (switch / leave / manage-if-admin), plus, for a Super Admin, the full
 * system-wide console (formerly a standalone `/workspaces` nav page) embedded right below it.
 */
const WorkspacesSection = () => {
    const { user } = useAuth()
    const isSuperAdmin = user.authority?.includes('super_admin') ?? false
    // Create gym: platform admin only, and only while the workspaceCreation feature is on (M1.20-D).
    const { isFeatureEnabled } = useMePolicy()
    const canCreate =
        isSuperAdmin && isFeatureEnabled(FEATURE_KEYS.workspaceCreation)

    const [workspaces, setWorkspaces] = useState<WorkspaceMembership[]>([])
    const [isLoading, setIsLoading] = useState(false)
    const [switchingId, setSwitchingId] = useState<string | null>(null)
    const [leavingId, setLeavingId] = useState<string | null>(null)
    const [managing, setManaging] = useState<{
        id: string
        name: string
        isCurrent: boolean
    } | null>(null)
    // Bumped whenever a rename/delete/leave here should be reflected in the Super Admin
    // "All Workspaces" console below — remounting it (via `key`) is the simplest way to force
    // its own independent fetch to re-run, since the two sections were built separately and
    // don't otherwise share state.
    const [superAdminRefreshKey, setSuperAdminRefreshKey] = useState(0)

    const load = () => {
        setIsLoading(true)
        apiGetMyWorkspaces()
            .then((res) => setWorkspaces(res.data ?? []))
            .catch(() => undefined)
            .finally(() => setIsLoading(false))
        setSuperAdminRefreshKey((k) => k + 1)
    }

    useEffect(() => {
        load()
    }, [])

    const handleSwitch = async (workspaceId: string) => {
        setSwitchingId(workspaceId)
        try {
            const res = await apiSwitchWorkspace(workspaceId)
            if (res.data?.accessToken) {
                tokenProvider.setToken(res.data.accessToken)
                window.location.href = '/'
            }
        } catch (error) {
            showErrorToast(error, 'Unable to switch workspace')
            setSwitchingId(null)
        }
    }

    const handleLeave = async (workspace: WorkspaceMembership) => {
        if (!window.confirm(`Leave "${workspace.workspaceName}"?`)) return
        setLeavingId(workspace.workspaceId)
        try {
            await apiLeaveWorkspace(workspace.workspaceId)
            if (workspace.isCurrent) {
                // Your current-workspace pointer just changed server-side — reload so the
                // app re-authenticates against it, same as switching workspace does.
                window.location.href = '/'
                return
            }
            toast.push(
                <Notification
                    title={`Left ${workspace.workspaceName}`}
                    type="success"
                />,
                { placement: 'top-center' },
            )
            load()
        } catch (error) {
            showErrorToast(error, 'Unable to leave workspace')
        } finally {
            setLeavingId(null)
        }
    }

    return (
        <div className="flex flex-col gap-8">
            <div>
                <div className="flex items-center justify-between mb-4">
                    <div>
                        <h4 className="mb-1">My Workspaces</h4>
                        <p className="text-sm text-gray-500">
                            Every workspace you belong to, and your role in
                            each.
                        </p>
                    </div>
                    {canCreate && (
                        <Link to="/workspaces/new">
                            <Button
                                variant="default"
                                icon={<PiPlusCircleDuotone />}
                            >
                                Create new workspace
                            </Button>
                        </Link>
                    )}
                </div>

                <div className="flex flex-col gap-2">
                    {workspaces.map((w) => {
                        const isAdmin = w.roleLevel <= 1
                        return (
                            <div
                                key={w.workspaceId}
                                className="flex items-center justify-between gap-3 p-3 rounded-lg border border-gray-200 dark:border-gray-600"
                            >
                                {w.logoUrl && (
                                    <img
                                        src={w.logoUrl}
                                        alt=""
                                        className="w-9 h-9 rounded object-contain shrink-0"
                                    />
                                )}
                                <div className="min-w-0 flex-1">
                                    <div className="flex items-center gap-2 flex-wrap">
                                        <p className="font-medium truncate">
                                            {w.displayName || w.workspaceName}
                                        </p>
                                        {w.isCurrent && (
                                            <Tag className="text-xs">
                                                Current
                                            </Tag>
                                        )}
                                        {!w.isWorkspaceActive && (
                                            <Tag className="text-xs bg-red-100 text-red-700">
                                                Suspended
                                            </Tag>
                                        )}
                                    </div>
                                    <p className="text-xs text-gray-500">
                                        {w.roleName}
                                    </p>
                                </div>
                                <div className="flex items-center gap-1 shrink-0">
                                    {!w.isCurrent && (
                                        <Button
                                            size="sm"
                                            variant="default"
                                            disabled={!w.isWorkspaceActive}
                                            loading={
                                                switchingId === w.workspaceId
                                            }
                                            onClick={() =>
                                                void handleSwitch(w.workspaceId)
                                            }
                                        >
                                            Switch
                                        </Button>
                                    )}
                                    {isAdmin && (
                                        <Button
                                            size="sm"
                                            variant="plain"
                                            icon={<PiGearDuotone />}
                                            onClick={() =>
                                                setManaging({
                                                    id: w.workspaceId,
                                                    name: w.workspaceName,
                                                    isCurrent: w.isCurrent,
                                                })
                                            }
                                        >
                                            Manage
                                        </Button>
                                    )}
                                    <Button
                                        size="sm"
                                        variant="plain"
                                        icon={<PiSignOutDuotone />}
                                        loading={leavingId === w.workspaceId}
                                        onClick={() => void handleLeave(w)}
                                    >
                                        Leave
                                    </Button>
                                </div>
                            </div>
                        )
                    })}
                    {!isLoading && workspaces.length === 0 && (
                        <p className="text-center text-gray-400 py-8">
                            No workspaces found.
                        </p>
                    )}
                </div>
            </div>

            {isSuperAdmin && (
                <div className="pt-6 -mx-4 md:-mx-6 border-t border-gray-200 dark:border-gray-600">
                    {/* The embedded page already carries its own "Workspaces" heading and "Add
                        Workspace" action — no need to repeat either here. */}
                    <SuperAdminWorkspaces key={superAdminRefreshKey} />
                </div>
            )}

            {managing && (
                <ManageWorkspaceDrawer
                    open={managing !== null}
                    workspaceId={managing.id}
                    workspaceName={managing.name}
                    isCurrent={managing.isCurrent}
                    onClose={() => setManaging(null)}
                    onChanged={load}
                />
            )}
        </div>
    )
}

export default WorkspacesSection
