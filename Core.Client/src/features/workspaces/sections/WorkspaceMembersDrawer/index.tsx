import { useEffect, useState } from 'react'
import Drawer from '@/kit/ui/Drawer'
import Button from '@/kit/ui/Button'
import Tag from '@/kit/ui/Tag'
import Spinner from '@/kit/ui/Spinner'
import {
    apiGetWorkspaceMembers,
    apiGetUserWorkspaces,
} from '@/infrastructure/api/workspaceApi'
import type {
    WorkspaceMember,
    WorkspaceMembership,
} from '@/infrastructure/api/workspaceApi'
import MemberFeaturesDrawer from '@/components/FeatureSwitches/MemberFeaturesDrawer'
import { PiArrowLeftDuotone, PiToggleRightDuotone } from 'react-icons/pi'

export interface WorkspaceMembersDrawerProps {
    open: boolean
    workspaceId: string | null
    workspaceName: string | null
    onClose: () => void
}

/**
 * Super Admin: "click a workspace, see the list of users; click any user, see his workspaces
 * and whether he's Admin or Member (or whatever his role) in each" — one drawer, two views:
 * the workspace's member list, and (drilling into a member) that person's own cross-workspace
 * membership list.
 */
const WorkspaceMembersDrawer = ({
    open,
    workspaceId,
    workspaceName,
    onClose,
}: WorkspaceMembersDrawerProps) => {
    const [members, setMembers] = useState<WorkspaceMember[]>([])
    const [isLoadingMembers, setIsLoadingMembers] = useState(false)

    const [viewingUser, setViewingUser] = useState<{
        id: string
        label: string
    } | null>(null)
    const [userWorkspaces, setUserWorkspaces] = useState<WorkspaceMembership[]>(
        [],
    )
    const [isLoadingUserWorkspaces, setIsLoadingUserWorkspaces] =
        useState(false)
    const [featuresFor, setFeaturesFor] = useState<{
        userId: string
        label: string
    } | null>(null)

    useEffect(() => {
        if (!open || !workspaceId) return
        setViewingUser(null)
        setIsLoadingMembers(true)
        apiGetWorkspaceMembers(workspaceId)
            .then((res) => setMembers(res.data ?? []))
            .catch(() => undefined)
            .finally(() => setIsLoadingMembers(false))
    }, [open, workspaceId])

    const openUserWorkspaces = (member: WorkspaceMember) => {
        const label =
            [member.firstName, member.lastName].filter(Boolean).join(' ') ||
            member.email
        setViewingUser({ id: member.userId, label })
        setIsLoadingUserWorkspaces(true)
        apiGetUserWorkspaces(member.userId)
            .then((res) => setUserWorkspaces(res.data ?? []))
            .catch(() => undefined)
            .finally(() => setIsLoadingUserWorkspaces(false))
    }

    return (
        <>
            <Drawer
                isOpen={open}
                onClose={onClose}
                onRequestClose={onClose}
                width={400}
                title={
                    viewingUser
                        ? `${viewingUser.label}'s workspaces`
                        : workspaceName
                          ? `Members of ${workspaceName}`
                          : 'Members'
                }
            >
                {viewingUser ? (
                    <div className="flex flex-col gap-3">
                        <Button
                            size="sm"
                            variant="plain"
                            icon={<PiArrowLeftDuotone />}
                            className="self-start"
                            onClick={() => setViewingUser(null)}
                        >
                            Back to members
                        </Button>
                        {isLoadingUserWorkspaces ? (
                            <div className="flex justify-center py-8">
                                <Spinner size={28} />
                            </div>
                        ) : (
                            <ul className="divide-y divide-gray-100 dark:divide-gray-700">
                                {userWorkspaces.map((w) => (
                                    <li
                                        key={w.workspaceId}
                                        className="py-3 flex items-center justify-between gap-2"
                                    >
                                        <span className="font-medium text-sm">
                                            {w.workspaceName}
                                        </span>
                                        <Tag className="text-xs">
                                            {w.roleName}
                                        </Tag>
                                    </li>
                                ))}
                                {userWorkspaces.length === 0 && (
                                    <p className="text-center text-gray-400 py-8 text-sm">
                                        No workspaces found.
                                    </p>
                                )}
                            </ul>
                        )}
                    </div>
                ) : isLoadingMembers ? (
                    <div className="flex justify-center py-8">
                        <Spinner size={28} />
                    </div>
                ) : (
                    <ul className="divide-y divide-gray-100 dark:divide-gray-700">
                        {members.map((member) => (
                            <li
                                key={member.userId}
                                className="flex items-center gap-1"
                            >
                                <button
                                    type="button"
                                    className="min-w-0 flex-1 py-3 flex items-center justify-between gap-2 text-left hover:bg-gray-50 dark:hover:bg-gray-700 -mx-1 px-1 rounded"
                                    onClick={() => openUserWorkspaces(member)}
                                >
                                    <span className="min-w-0">
                                        <span className="block font-medium text-sm truncate">
                                            {[member.firstName, member.lastName]
                                                .filter(Boolean)
                                                .join(' ') || member.email}
                                        </span>
                                        <span className="block text-xs text-gray-500 truncate">
                                            {member.email}
                                        </span>
                                    </span>
                                    <Tag className="text-xs shrink-0">
                                        {member.roleName}
                                    </Tag>
                                </button>
                                <Button
                                    size="sm"
                                    variant="plain"
                                    title="Features"
                                    icon={<PiToggleRightDuotone />}
                                    onClick={() =>
                                        setFeaturesFor({
                                            userId: member.userId,
                                            label:
                                                [
                                                    member.firstName,
                                                    member.lastName,
                                                ]
                                                    .filter(Boolean)
                                                    .join(' ') || member.email,
                                        })
                                    }
                                />
                            </li>
                        ))}
                        {members.length === 0 && (
                            <p className="text-center text-gray-400 py-8 text-sm">
                                No members found.
                            </p>
                        )}
                    </ul>
                )}
            </Drawer>
            <MemberFeaturesDrawer
                workspaceId={workspaceId ?? ''}
                userId={featuresFor?.userId ?? null}
                memberLabel={featuresFor?.label ?? ''}
                onClose={() => setFeaturesFor(null)}
            />
        </>
    )
}

export default WorkspaceMembersDrawer
