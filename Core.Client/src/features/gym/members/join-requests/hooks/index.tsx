import { createElement, useCallback, useMemo, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import useListPage from '@/components/ListPage/hooks/useListPage'
import { ConflictError, NotFoundError } from '@/core'
import useUnavailable from '@/features/gym/shared/useUnavailable'
import { Notification, toast } from '@/kit/ui'
import Avatar from '@/kit/ui/Avatar'
import Button from '@/kit/ui/Button'
import Tag from '@/kit/ui/Tag'
import {
    apiApproveJoinRequest,
    apiBlockPerson,
    apiGetBlockedPeople,
    apiGetJoinRequests,
    apiRejectJoinRequest,
    apiUnblockPerson,
} from '@/infrastructure/api/gym/gymAdminApi'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import { showTimestamp } from '../../format'
import type { ColumnDef } from '@tanstack/react-table'
import type { PagedResult } from '@/infrastructure/api/utils/paging'
import type {
    JoinRequestFilters,
    JoinRequestRow,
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

    const state = useListPage<JoinRequestRow, never, JoinRequestFilters>({
        getId: (request) => request.userId,
        getName: (request) => request.displayName,
        initialFilters: INITIAL_FILTERS,
        labels,
        fetchPage: ({
            page,
            pageSize,
            filters: { status },
        }): Promise<PagedResult<JoinRequestRow>> =>
            track<PagedResult<JoinRequestRow>>(
                status === 'Blocked'
                    ? apiGetBlockedPeople({ page, pageSize })
                    : apiGetJoinRequests({ page, pageSize, status }),
            ),
    })
    const { reload } = state.list
    const { status } = state.filters
    const ask = useCallback(
        (kind: PendingDecision['kind'], request: JoinRequestRow) => {
            setDecision({ kind, request })
            setReason('')
            setIsConfirmOpen(true)
        },
        [],
    )

    const rowActions = useCallback(
        (request: JoinRequestRow) => {
            if ('blockedAt' in request) {
                return (
                    <Button size="sm" onClick={() => ask('unblock', request)}>
                        {t('gym.joinRequests.unblock.action')}
                    </Button>
                )
            }
            return (
                <>
                    {request.status === 'Pending' && (
                        <>
                            <Button
                                size="sm"
                                variant="solid"
                                onClick={() => ask('approve', request)}
                            >
                                {t('gym.joinRequests.approve.action')}
                            </Button>
                            <Button
                                size="sm"
                                onClick={() => ask('reject', request)}
                            >
                                {t('gym.joinRequests.reject.action')}
                            </Button>
                        </>
                    )}
                    {!request.isBlocked && (
                        <Button
                            size="sm"
                            variant="plain"
                            onClick={() => ask('block', request)}
                        >
                            {t('gym.joinRequests.block.action')}
                        </Button>
                    )}
                </>
            )
        },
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
            else if (kind === 'block') await apiBlockPerson(request.userId)
            else if (kind === 'unblock') await apiUnblockPerson(request.userId)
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
                // The only conflict a block can get is "already an active member".
                const problem =
                    kind === 'block' && error instanceof ConflictError
                        ? 'block.activeMember'
                        : kind === 'block'
                          ? 'block.notFound'
                          : 'notPending'
                showToast(t(`gym.joinRequests.${problem}`), 'danger')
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
        const person: ColumnDef<JoinRequestRow> = {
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
                    {'isBlocked' in original && original.isBlocked && (
                        <Tag>{t('gym.joinRequests.blocked')}</Tag>
                    )}
                </div>
            ),
        }
        // While the filter changes, rows of the previous list are still shown, so each cell checks its row.
        if (status === 'Blocked') {
            const blockedColumns: ColumnDef<JoinRequestRow>[] = [
                person,
                {
                    id: 'blockedAt',
                    header: t('gym.joinRequests.blockedAt'),
                    cell: ({ row: { original } }) =>
                        'blockedAt' in original &&
                        showTimestamp(original.blockedAt),
                },
                {
                    id: 'blockedBy',
                    header: t('gym.joinRequests.blockedBy'),
                    cell: ({ row: { original } }) =>
                        'blockedAt' in original && original.blockedByName,
                },
            ]
            return blockedColumns
        }
        const all: ColumnDef<JoinRequestRow>[] = [
            person,
            {
                id: 'requestedAt',
                header: t('gym.joinRequests.requestedAt'),
                cell: ({ row: { original } }) =>
                    'requestedAt' in original &&
                    showTimestamp(original.requestedAt),
            },
            {
                id: 'invitedBy',
                header: t('gym.joinRequests.invitedBy'),
                cell: ({ row: { original } }) =>
                    'requestedAt' in original &&
                    (original.referredByName ?? t('gym.joinRequests.gymCode')),
            },
        ]
        if (status === 'Rejected') {
            all.push(
                {
                    id: 'decidedAt',
                    header: t('gym.joinRequests.decidedAt'),
                    cell: ({ row: { original } }) =>
                        'decidedAt' in original &&
                        original.decidedAt &&
                        showTimestamp(original.decidedAt),
                },
                {
                    id: 'decidedBy',
                    header: t('gym.joinRequests.decidedBy'),
                    cell: ({ row: { original } }) =>
                        'decidedByName' in original && original.decidedByName,
                },
            )
        }
        return all
    }, [t, status])

    return {
        state:
            status === 'Blocked'
                ? {
                      ...state,
                      labels: {
                          ...state.labels,
                          loadFailed: t('gym.joinRequests.blockedLoadFailed'),
                      },
                  }
                : state,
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
