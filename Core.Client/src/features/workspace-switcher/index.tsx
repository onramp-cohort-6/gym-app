import { Link } from 'react-router'
import Dropdown from '@/kit/ui/Dropdown'
import Tag from '@/kit/ui/Tag'
import {
    PiBuildingsDuotone,
    PiCheckBold,
    PiUserPlusDuotone,
    PiPlusCircleDuotone,
} from 'react-icons/pi'
import AddMemberDialog from './AddMemberDialog'
import useWorkspaceSwitcher from './hooks'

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
    const {
        workspaces,
        current,
        addMemberOpen,
        setAddMemberOpen,
        canSwitch,
        canInvite,
        canCreate,
        loadWorkspaces,
        handleSwitch,
    } = useWorkspaceSwitcher()

    if (!current || (!canSwitch && !canInvite && !canCreate)) return null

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
