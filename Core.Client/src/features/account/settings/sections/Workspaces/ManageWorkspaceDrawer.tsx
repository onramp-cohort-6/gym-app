import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import Drawer from '@/kit/ui/Drawer'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Select from '@/kit/ui/Select'
import Tag from '@/kit/ui/Tag'
import Spinner from '@/kit/ui/Spinner'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { FormItem } from '@/kit/ui/Form'
import { showFeatureAwareErrorToast as showErrorToast } from '@/utils/featureDisabled'
import { useMePolicy } from '@/hooks/useMePolicy'
import usePagedList from '@/hooks/usePagedList'
import PagedFooter, { PagedSearch } from '@/components/PagedFooter'
import AddMemberDialog from '@/features/workspace-switcher/AddMemberDialog'
import { useSessionUser } from '@/store/authStore'
import { FEATURE_KEYS } from '@/configs/featureKeys'
import ApiKeys from './ApiKeys'
import PendingInvites from './PendingInvites'
import Webhooks from './Webhooks'
import Branding from './Branding'
import {
    apiUpdateWorkspace,
    apiDeleteWorkspace,
    apiGetWorkspaceMembers,
    apiUpdateWorkspaceMemberRole,
    apiRemoveWorkspaceMember,
    apiGetWorkspaceAssignableRoles,
} from '@/infrastructure/api/workspaceApi'
import type {
    WorkspaceMember,
    WorkspaceRole,
} from '@/infrastructure/api/workspaceApi'
import MemberFeaturesDrawer from '@/components/FeatureSwitches/MemberFeaturesDrawer'
import {
    PiPlusDuotone,
    PiToggleRightDuotone,
    PiTrashDuotone,
} from 'react-icons/pi'

export interface ManageWorkspaceDrawerProps {
    open: boolean
    workspaceId: string
    workspaceName: string
    /** True when this is the caller's session workspace — branding is editable only there. */
    isCurrent: boolean
    onClose: () => void
    onChanged: () => void
}

/**
 * "As workspace admin, I want to modify workspace name and users" plus "delete the workspace" —
 * one drawer covering rename, the member list (change role / remove), add-or-invite, and delete.
 * Opened from either the per-user "My Workspaces" list or the Super Admin "All Workspaces"
 * console — same drawer either way.
 */
const ManageWorkspaceDrawer = ({
    open,
    workspaceId,
    workspaceName,
    isCurrent,
    onClose,
    onChanged,
}: ManageWorkspaceDrawerProps) => {
    const { t } = useTranslation()
    const mePolicy = useMePolicy()
    const canInvite = mePolicy.isFeatureAvailable('inviteByEmail')
    // API keys always belong to the SESSION workspace (the endpoints say "mine"), so the section only
    // shows when this drawer is for it and the feature is on.
    const sessionWorkspaceId = useSessionUser((state) => state.user.workspaceId)
    const canManageApiKeys =
        mePolicy.isFeatureEnabled(FEATURE_KEYS.apiKeys) &&
        sessionWorkspaceId === workspaceId
    const [name, setName] = useState(workspaceName)
    const [isRenaming, setIsRenaming] = useState(false)
    const [roles, setRoles] = useState<WorkspaceRole[]>([])
    const [pendingUserIds, setPendingUserIds] = useState<Set<string>>(new Set())
    const [isAddMemberOpen, setIsAddMemberOpen] = useState(false)
    const [invitesRefreshKey, setInvitesRefreshKey] = useState(0)
    const [featuresFor, setFeaturesFor] = useState<{
        userId: string
        label: string
    } | null>(null)
    const [isConfirmingDelete, setIsConfirmingDelete] = useState(false)
    const [isDeleting, setIsDeleting] = useState(false)

    const memberList = usePagedList<WorkspaceMember>({
        enabled: open,
        resetKey: workspaceId,
        fetchPage: async (params) =>
            (await apiGetWorkspaceMembers(workspaceId, params)).data,
    })
    const members = memberList.items
    const isLoadingMembers = memberList.isLoading
    const loadMembers = memberList.reload

    useEffect(() => {
        if (!open) return
        setName(workspaceName)
        setIsConfirmingDelete(false)
        apiGetWorkspaceAssignableRoles(workspaceId)
            .then((res) => setRoles(res.data ?? []))
            .catch(() => undefined)
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [open, workspaceId])

    const roleOptions = roles.map((r) => ({ value: r.id, label: r.name }))

    const withPendingMember = async (
        userId: string,
        action: () => Promise<void>,
    ) => {
        setPendingUserIds((prev) => new Set(prev).add(userId))
        try {
            await action()
        } finally {
            setPendingUserIds((prev) => {
                const next = new Set(prev)
                next.delete(userId)
                return next
            })
        }
    }

    const handleRename = async () => {
        if (!name.trim() || name === workspaceName) return
        setIsRenaming(true)
        try {
            await apiUpdateWorkspace(workspaceId, name.trim())
            toast.push(
                <Notification title="Workspace renamed" type="success" />,
                { placement: 'top-center' },
            )
            onChanged()
        } catch (error) {
            showErrorToast(error, 'Unable to rename workspace')
        } finally {
            setIsRenaming(false)
        }
    }

    const handleRoleChange = (userId: string, roleId: string) =>
        withPendingMember(userId, async () => {
            try {
                await apiUpdateWorkspaceMemberRole(workspaceId, userId, roleId)
                loadMembers()
            } catch (error) {
                showErrorToast(error, 'Unable to change role')
            }
        })

    const handleRemoveMember = (userId: string) =>
        withPendingMember(userId, async () => {
            try {
                await apiRemoveWorkspaceMember(workspaceId, userId)
                toast.push(
                    <Notification title="Member removed" type="success" />,
                    { placement: 'top-center' },
                )
                loadMembers()
            } catch (error) {
                showErrorToast(error, 'Unable to remove member')
            }
        })

    const handleDelete = async () => {
        setIsDeleting(true)
        try {
            await apiDeleteWorkspace(workspaceId)
            toast.push(
                <Notification title="Workspace deleted" type="success" />,
                { placement: 'top-center' },
            )
            onChanged()
            onClose()
        } catch (error) {
            showErrorToast(error, 'Unable to delete workspace')
        } finally {
            setIsDeleting(false)
        }
    }

    return (
        <>
            <Drawer
                isOpen={open}
                title="Manage workspace"
                width={440}
                onClose={onClose}
                onRequestClose={onClose}
            >
                <div className="flex flex-col gap-6 p-1">
                    <FormItem label="Workspace name">
                        <div className="flex gap-2">
                            <Input
                                value={name}
                                onChange={(e) => setName(e.target.value)}
                            />
                            <Button
                                variant="solid"
                                loading={isRenaming}
                                disabled={
                                    !name.trim() || name === workspaceName
                                }
                                onClick={() => void handleRename()}
                            >
                                Save
                            </Button>
                        </div>
                    </FormItem>

                    <Branding
                        workspaceId={workspaceId}
                        open={open}
                        isCurrent={isCurrent}
                        onChanged={onChanged}
                    />

                    <div>
                        <div className="flex items-center justify-between mb-2">
                            <p className="font-medium">Members</p>
                            <Button
                                size="xs"
                                variant="plain"
                                icon={<PiPlusDuotone />}
                                onClick={() => setIsAddMemberOpen(true)}
                            >
                                {canInvite
                                    ? 'Add or invite'
                                    : t('policy.members.addAction')}
                            </Button>
                        </div>
                        <PagedSearch
                            className="mb-2"
                            value={memberList.searchInput}
                            placeholder={t('policy.members.search')}
                            onChange={memberList.setSearchInput}
                        />
                        {isLoadingMembers && members.length === 0 ? (
                            <div className="flex justify-center py-8">
                                <Spinner size={28} />
                            </div>
                        ) : (
                            <ul className="flex flex-col gap-2">
                                {members.map((member) => (
                                    <li
                                        key={member.userId}
                                        className="flex items-center justify-between gap-2 p-2 rounded-lg border border-gray-200 dark:border-gray-600"
                                    >
                                        <div className="min-w-0">
                                            <p className="text-sm font-medium truncate">
                                                {[
                                                    member.firstName,
                                                    member.lastName,
                                                ]
                                                    .filter(Boolean)
                                                    .join(' ') || member.email}
                                            </p>
                                            <p className="text-xs text-gray-500 truncate">
                                                {member.email}
                                            </p>
                                            {!member.isActive && (
                                                <Tag className="text-xs mt-1">
                                                    Inactive
                                                </Tag>
                                            )}
                                        </div>
                                        <div className="flex items-center gap-1 shrink-0">
                                            <Select
                                                size="sm"
                                                className="w-32"
                                                options={roleOptions}
                                                value={
                                                    roleOptions.find(
                                                        (o) =>
                                                            o.value ===
                                                            member.roleId,
                                                    ) ?? null
                                                }
                                                isDisabled={pendingUserIds.has(
                                                    member.userId,
                                                )}
                                                onChange={(opt) => {
                                                    const value = (
                                                        opt as {
                                                            value: string
                                                        } | null
                                                    )?.value
                                                    if (value)
                                                        void handleRoleChange(
                                                            member.userId,
                                                            value,
                                                        )
                                                }}
                                            />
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
                                                                .join(' ') ||
                                                            member.email,
                                                    })
                                                }
                                            />
                                            <Button
                                                size="sm"
                                                variant="plain"
                                                icon={<PiTrashDuotone />}
                                                loading={pendingUserIds.has(
                                                    member.userId,
                                                )}
                                                onClick={() =>
                                                    void handleRemoveMember(
                                                        member.userId,
                                                    )
                                                }
                                            />
                                        </div>
                                    </li>
                                ))}
                            </ul>
                        )}
                        <PagedFooter
                            page={memberList.page}
                            pageSize={memberList.pageSize}
                            totalCount={memberList.totalCount}
                            onPageChange={memberList.setPage}
                        />
                    </div>

                    {canManageApiKeys && (
                        <ApiKeys workspaceId={workspaceId} open={open} />
                    )}

                    {canInvite && (
                        <PendingInvites
                            workspaceId={workspaceId}
                            open={open}
                            refreshKey={invitesRefreshKey}
                        />
                    )}

                    <Webhooks workspaceId={workspaceId} open={open} />

                    <div className="pt-4 border-t border-gray-200 dark:border-gray-600">
                        {isConfirmingDelete ? (
                            <div className="flex flex-col gap-2">
                                <p className="text-sm text-red-500">
                                    Delete &ldquo;{workspaceName}&rdquo;
                                    permanently? This can&apos;t be undone.
                                </p>
                                <div className="flex gap-2">
                                    <Button
                                        size="sm"
                                        variant="default"
                                        onClick={() =>
                                            setIsConfirmingDelete(false)
                                        }
                                    >
                                        Cancel
                                    </Button>
                                    <Button
                                        size="sm"
                                        variant="solid"
                                        customColorClass={() =>
                                            'bg-red-500 hover:bg-red-600'
                                        }
                                        loading={isDeleting}
                                        onClick={() => void handleDelete()}
                                    >
                                        Delete workspace
                                    </Button>
                                </div>
                            </div>
                        ) : (
                            <Button
                                size="sm"
                                variant="plain"
                                icon={<PiTrashDuotone />}
                                customColorClass={() =>
                                    'text-red-500 hover:text-red-600 hover:bg-red-50'
                                }
                                onClick={() => setIsConfirmingDelete(true)}
                            >
                                Delete workspace
                            </Button>
                        )}
                    </div>
                </div>
            </Drawer>

            <MemberFeaturesDrawer
                workspaceId={workspaceId}
                userId={featuresFor?.userId ?? null}
                memberLabel={featuresFor?.label ?? ''}
                onClose={() => setFeaturesFor(null)}
            />
            <AddMemberDialog
                open={isAddMemberOpen}
                workspaceId={workspaceId}
                workspaceName={workspaceName}
                onClose={() => setIsAddMemberOpen(false)}
                onAdded={() => {
                    loadMembers()
                    setInvitesRefreshKey((k) => k + 1)
                }}
            />
        </>
    )
}

export default ManageWorkspaceDrawer
