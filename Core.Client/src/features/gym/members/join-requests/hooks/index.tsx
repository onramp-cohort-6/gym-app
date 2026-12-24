import { createElement, useCallback, useMemo, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import useListPage from '@/components/ListPage/hooks/useListPage'
import { ConflictError, NotFoundError } from '@/core'
import useUnavailable from '@/features/gym/shared/useUnavailable'
import { Notification, toast } from '@/kit/ui'
import Avatar from '@/kit/ui/Avatar'
import Button from '@/kit/ui/Button'
import {
    apiApproveJoinRequest,
    apiGetJoinRequests,
    apiRejectJoinRequest,
} from '@/infrastructure/api/gym/gymAdminApi'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import { showTimestamp } from '../../format'
import type { ColumnDef } from '@tanstack/react-table'
import type { JoinRequestRowDto } from '@/infrastructure/api/gym/gymAdminApi'
import type {
    JoinRequestFilters,
    JoinRequestsState,
    PendingDecision,
} from '../interfaces'

const INITIAL_FILTERS: JoinRequestFilters = { status: 'Pending' }

const showToast = (title: string, type: 'success' | 'danger') =>
    toast.push(createElement(Notification, { title, type }), {
        placement: 'top-center',
    })

export default function useJoinRequests(): JoinRequestsState {
    const { t } = useTranslation()
    const { unavailable, track } = useUnavailable()
    const [decision, setDecision] = useState<PendingDecision | null>(null)
    const [isConfirmOpen, setIsConfirmOpen] = useState(false)
    const [isSaving, setIsSaving] = useState(false)
    const [reason, setReason] = useState('')
    const inFlight = useRef(false)

    const labels = useMemo(
        () => ({
            loadFailed: t('gym.joinRequests.loadFailed'),
            retry: t('gym.members.retry'),
        }),
        [t],
    )

    const state = useListPage<JoinRequestRowDto, never, JoinRequestFilters>({
        getId: (request) => request.userId,
        getName: (request) => request.displayName,
        initialFilters: INITIAL_FILTERS,
        labels,
        fetchPage: ({ page, pageSize, filters }) =>
            track(
                apiGetJoinRequests({ page, pageSize, status: filters.status }),
            ),
    })
    const { reload } = state.list
    const isRejectedList = state.filters.status === 'Rejected'

    const ask = useCallback(
        (kind: PendingDecision['kind'], request: JoinRequestRowDto) => {
            setDecision({ kind, request })
            setReason('')
            setIsConfirmOpen(true)
        },
        [],
    )

    const rowActions = useCallback(
        (request: JoinRequestRowDto) =>
            request.status === 'Pending' && (
                <>
                    <Button
                        size="sm"
                        variant="solid"
                        onClick={() => ask('approve', request)}
                    >
                        {t('gym.joinRequests.approve.action')}
                    </Button>
                    <Button size="sm" onClick={() => ask('reject', request)}>
                        {t('gym.joinRequests.reject.action')}
                    </Button>
                </>
            ),
        [ask, t],
    )

    const close = useCallback(() => {
        if (!inFlight.current) setIsConfirmOpen(false)
    }, [])

    const confirm = useCallback(async () => {
        if (!decision || inFlight.current) return
        inFlight.current = true
        setIsSaving(true)
        const { kind, request } = decision
        try {
            if (kind === 'approve') await apiApproveJoinRequest(request.userId)
            else {
                await apiRejectJoinRequest(
                    request.userId,
                    reason.trim() || null,
                )
            }
            showToast(
                t(`gym.joinRequests.${kind}.done`, {
                    name: request.displayName,
                }),
                'success',
            )
            setIsConfirmOpen(false)
            reload()
        } catch (error) {
            // Someone else decided, or the request is gone: show the list as it is now.
            if (
                error instanceof ConflictError ||
                error instanceof NotFoundError
            ) {
                showToast(t('gym.joinRequests.notPending'), 'danger')
                setIsConfirmOpen(false)
                reload()
            } else {
                showApiErrorToast(error, t('gym.joinRequests.failed'))
            }
        } finally {
            inFlight.current = false
            setIsSaving(false)
        }
    }, [decision, reason, reload, t])

    const columns = useMemo(() => {
        const all: ColumnDef<JoinRequestRowDto>[] = [
            {
                id: 'person',
                header: t('gym.joinRequests.person'),
                cell: ({ row: { original } }) => (
                    <div className="flex items-center gap-2 font-semibold">
                        <Avatar
                            size={32}
                            shape="circle"
                            src={original.avatarUrl ?? undefined}
                            alt=""
                        >
                            {original.displayName.charAt(0)}
                        </Avatar>
                        {original.displayName}
                    </div>
                ),
            },
            {
                id: 'requestedAt',
                header: t('gym.joinRequests.requestedAt'),
                cell: ({ row: { original } }) =>
                    showTimestamp(original.requestedAt),
            },
            {
                id: 'invitedBy',
                header: t('gym.joinRequests.invitedBy'),
                cell: ({ row: { original } }) =>
                    original.referredByName ?? t('gym.joinRequests.gymCode'),
            },
        ]
        if (isRejectedList) {
            all.push(
                {
                    id: 'decidedAt',
                    header: t('gym.joinRequests.decidedAt'),
                    cell: ({ row: { original } }) =>
                        original.decidedAt && showTimestamp(original.decidedAt),
                },
                {
                    id: 'decidedBy',
                    header: t('gym.joinRequests.decidedBy'),
                    cell: ({ row: { original } }) => original.decidedByName,
                },
            )
        }
        return all
    }, [t, isRejectedList])

    return {
        state,
        columns,
        rowActions,
        unavailable,
        decision,
        isConfirmOpen,
        isSaving,
        reason,
        setReason,
        close,
        confirm: () => void confirm(),
    }
}
