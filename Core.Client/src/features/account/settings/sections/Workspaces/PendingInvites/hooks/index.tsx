import { useCallback, useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { showFeatureAwareErrorToast as showErrorToast } from '@/utils/featureDisabled'
import {
    apiGetWorkspaceInvites,
    apiResendWorkspaceInvite,
    apiRevokeWorkspaceInvite,
} from '@/infrastructure/api/workspaceApi'
import type { WorkspaceInviteSummary } from '@/infrastructure/api/workspaceApi'
import type { PendingInvitesProps, PendingInvitesState } from '../interfaces'

/** State and actions behind the pending-invites list of the manage-workspace drawer. */
export default function usePendingInvites({
    workspaceId,
    open,
    refreshKey,
}: PendingInvitesProps): PendingInvitesState {
    const { t } = useTranslation()
    const [invites, setInvites] = useState<WorkspaceInviteSummary[]>([])
    const [isLoading, setIsLoading] = useState(false)
    const [busyIds, setBusyIds] = useState<Set<string>>(new Set())
    const [revokeTarget, setRevokeTarget] =
        useState<WorkspaceInviteSummary | null>(null)

    const load = useCallback(() => {
        setIsLoading(true)
        apiGetWorkspaceInvites(workspaceId)
            .then((res) => setInvites(res.data ?? []))
            .catch(() => setInvites([]))
            .finally(() => setIsLoading(false))
    }, [workspaceId])

    useEffect(() => {
        if (!open) return
        load()
    }, [open, refreshKey, load])

    const withBusy = async (id: string, action: () => Promise<void>) => {
        setBusyIds((prev) => new Set(prev).add(id))
        try {
            await action()
        } finally {
            setBusyIds((prev) => {
                const next = new Set(prev)
                next.delete(id)
                return next
            })
        }
    }

    const onResend = (invite: WorkspaceInviteSummary) =>
        withBusy(invite.id, async () => {
            try {
                await apiResendWorkspaceInvite(workspaceId, invite.id)
                toast.push(
                    <Notification
                        title={t('policy.invites.resent', {
                            email: invite.email,
                        })}
                        type="success"
                    />,
                    { placement: 'top-center' },
                )
                load()
            } catch (error) {
                showErrorToast(error, t('policy.invites.resendFailed'))
            }
        })

    const onConfirmRevoke = async () => {
        const target = revokeTarget
        if (!target) return
        await withBusy(target.id, async () => {
            try {
                await apiRevokeWorkspaceInvite(workspaceId, target.id)
                toast.push(
                    <Notification
                        title={t('policy.invites.revoked', {
                            email: target.email,
                        })}
                        type="success"
                    />,
                    { placement: 'top-center' },
                )
                setRevokeTarget(null)
                load()
            } catch (error) {
                showErrorToast(error, t('policy.invites.revokeFailed'))
            }
        })
    }

    return {
        invites,
        isLoading,
        busyIds,
        revokeTarget,
        onResend,
        onAskRevoke: setRevokeTarget,
        onCancelRevoke: () => setRevokeTarget(null),
        onConfirmRevoke,
    }
}
