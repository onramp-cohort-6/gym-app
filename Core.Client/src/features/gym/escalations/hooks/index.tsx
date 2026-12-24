import { useMemo } from 'react'
import { useTranslation } from 'react-i18next'
import dayjs from 'dayjs'
import Avatar from '@/kit/ui/Avatar'
import Tag from '@/kit/ui/Tag'
import useListPage from '@/components/ListPage/hooks/useListPage'
import { NotImplementedError } from '@/core'
import { parseTimestamp } from '@/infrastructure/api/gym/dates'
import { apiGetEscalations } from '@/infrastructure/api/gym/assistantEscalationApi'
import { STATUS_CLASS, STATUSES } from '../constants'
import useOpenEscalation from './useOpenEscalation'
import type { ColumnDef } from '@tanstack/react-table'
import type { EscalationRowDto } from '@/infrastructure/api/gym/assistantEscalationApi'
import type { EscalationFilters, EscalationsState } from '../interfaces'

const INITIAL_FILTERS: EscalationFilters = { status: 'Open' }

export default function useEscalations(): EscalationsState {
    const { t } = useTranslation()

    const labels = useMemo(
        () => ({
            editTitle: t('gym.escalations.drawerTitle'),
            loadFailed: t('gym.escalations.loadFailed'),
            retry: t('gym.escalations.retry'),
        }),
        [t],
    )

    const state = useListPage<EscalationRowDto, never, EscalationFilters>({
        getId: (row) => row.id,
        getName: (row) => row.question,
        initialFilters: INITIAL_FILTERS,
        labels,
        fetchPage: ({ page, pageSize, filters }) =>
            apiGetEscalations({
                page,
                pageSize,
                status: filters.status || undefined,
            }),
    })

    const opened = useOpenEscalation(
        state.drawer.item,
        state.drawer.close,
        state.list.reload,
    )

    const columns: ColumnDef<EscalationRowDto>[] = useMemo(
        () => [
            {
                id: 'member',
                header: t('gym.escalations.member'),
                cell: ({ row: { original } }) => (
                    <span className="flex items-center gap-2 font-semibold">
                        <Avatar
                            size={32}
                            shape="circle"
                            src={original.member.avatarUrl ?? undefined}
                            alt=""
                        >
                            {original.member.displayName.charAt(0)}
                        </Avatar>
                        {original.member.displayName}
                    </span>
                ),
            },
            {
                id: 'question',
                header: t('gym.escalations.question'),
                cell: ({ row: { original } }) => (
                    <span className="line-clamp-2" dir="auto">
                        {original.question}
                    </span>
                ),
            },
            {
                id: 'reason',
                header: t('gym.escalations.reason'),
                cell: ({ row: { original } }) =>
                    t(`gym.escalations.reasons.${original.reason}`),
            },
            {
                id: 'status',
                header: t('gym.escalations.status'),
                cell: ({ row: { original } }) => (
                    <Tag className={STATUS_CLASS[original.status]}>
                        {t(`gym.escalations.statuses.${original.status}`)}
                    </Tag>
                ),
            },
            {
                id: 'createdAt',
                header: t('gym.escalations.createdAt'),
                cell: ({ row: { original } }) =>
                    dayjs(parseTimestamp(original.createdAt)).format(
                        'D MMM YYYY, HH:mm',
                    ),
            },
        ],
        [t],
    )

    const statusOptions = useMemo(
        () => [
            { value: '' as const, label: t('gym.escalations.allStatuses') },
            ...STATUSES.map((value) => ({
                value,
                label: t(`gym.escalations.statuses.${value}`),
            })),
        ],
        [t],
    )

    const isUnavailable = state.list.error instanceof NotImplementedError

    return {
        state: {
            ...state,
            labels: isUnavailable
                ? {
                      ...state.labels,
                      loadFailed: t('gym.escalations.unavailable'),
                  }
                : state.labels,
            // The drawer must not close while an answer or a close is on its way.
            drawer: {
                ...state.drawer,
                isSubmitting: opened.pending !== null,
            },
        },
        columns,
        statusOptions,
        opened,
    }
}
