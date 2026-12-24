import { createElement, useCallback, useMemo, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import {
    PiListNumbersDuotone,
    PiMegaphoneDuotone,
    PiTrashDuotone,
} from 'react-icons/pi'
import useListPage from '@/components/ListPage/hooks/useListPage'
import { showTimestamp } from '@/features/gym/members/format'
import useUnavailable from '@/features/gym/shared/useUnavailable'
import { Notification, toast } from '@/kit/ui'
import Button from '@/kit/ui/Button'
import Tag from '@/kit/ui/Tag'
import Tooltip from '@/kit/ui/Tooltip'
import {
    apiCreateChallenge,
    apiDeleteChallenge,
    apiGetChallenges,
    apiPublishChallenge,
    apiUpdateChallenge,
} from '@/infrastructure/api/gym/challengeApi'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import useStandings from './useStandings'
import type { ReactNode } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import type {
    ChallengeListItemDto,
    CreateChallengeRequest,
} from '@/infrastructure/api/gym/challengeApi'
import type { ChallengeFilters, ChallengesState } from '../interfaces'

const INITIAL_FILTERS: ChallengeFilters = { status: '' }

export default function useChallenges(): ChallengesState {
    const { t } = useTranslation()
    const { unavailable, track } = useUnavailable()
    const standings = useStandings()
    const [publishing, setPublishing] = useState<ChallengeListItemDto | null>(
        null,
    )
    const [isPublishOpen, setIsPublishOpen] = useState(false)
    const [isPublishSaving, setIsPublishSaving] = useState(false)
    const inFlight = useRef(false)

    const labels = useMemo(
        () => ({
            add: t('gym.challenges.add'),
            edit: t('gym.challenges.edit'),
            remove: t('gym.challenges.delete'),
            cancel: t('gym.challenges.cancel'),
            searchPlaceholder: t('gym.challenges.search'),
            createTitle: t('gym.challenges.add'),
            editTitle: t('gym.challenges.edit'),
            removeTitle: t('gym.challenges.deleteTitle'),
            removeMessage: (name: string) =>
                t('gym.challenges.deleteMessage', { name }),
            created: t('gym.challenges.created'),
            updated: t('gym.challenges.updated'),
            removed: t('gym.challenges.removed'),
            saveFailed: t('gym.challenges.saveFailed'),
            removeFailed: t('gym.challenges.deleteFailed'),
            loadFailed: t('gym.challenges.loadFailed'),
            retry: t('gym.challenges.retry'),
        }),
        [t],
    )

    const state = useListPage<
        ChallengeListItemDto,
        CreateChallengeRequest,
        ChallengeFilters
    >({
        getId: (challenge) => challenge.id,
        getName: (challenge) => challenge.title,
        initialFilters: INITIAL_FILTERS,
        labels,
        // The endpoint returns every challenge at once, so search and paging happen here.
        fetchPage: async ({ page = 1, pageSize = 20, search, filters }) => {
            const all = await track(
                apiGetChallenges({ status: filters.status || undefined }),
            )
            const term = search?.trim().toLowerCase() ?? ''
            const matching = all.filter((challenge) =>
                challenge.title.toLowerCase().includes(term),
            )
            const start = (page - 1) * pageSize
            return {
                items: matching.slice(start, start + pageSize),
                page,
                pageSize,
                totalCount: matching.length,
                totalPages: Math.ceil(matching.length / pageSize),
            }
        },
        create: apiCreateChallenge,
        update: (challenge, values) => apiUpdateChallenge(challenge.id, values),
        remove: (challenge) => apiDeleteChallenge(challenge.id),
    })
    const { reload } = state.list
    const openRemoval = state.removal.open
    const openStandings = standings.open

    const rowActions = useCallback(
        (challenge: ChallengeListItemDto) => {
            const action = (
                label: string,
                icon: ReactNode,
                onClick: () => void,
            ) => (
                <Tooltip title={label}>
                    <Button
                        size="sm"
                        variant="plain"
                        icon={icon}
                        aria-label={label}
                        onClick={onClick}
                    />
                </Tooltip>
            )
            if (challenge.status !== 'Draft') {
                return action(
                    t('gym.challenges.standings'),
                    <PiListNumbersDuotone />,
                    () => openStandings(challenge),
                )
            }
            return (
                <>
                    {action(
                        t('gym.challenges.publish'),
                        <PiMegaphoneDuotone />,
                        () => {
                            setPublishing(challenge)
                            setIsPublishOpen(true)
                        },
                    )}
                    {action(
                        t('gym.challenges.delete'),
                        <PiTrashDuotone />,
                        () => openRemoval(challenge),
                    )}
                </>
            )
        },
        [t, openRemoval, openStandings],
    )

    const closePublish = useCallback(() => {
        if (!inFlight.current) setIsPublishOpen(false)
    }, [])

    const confirmPublish = useCallback(async () => {
        if (!publishing || inFlight.current) return
        inFlight.current = true
        setIsPublishSaving(true)
        try {
            await apiPublishChallenge(publishing.id)
            toast.push(
                createElement(Notification, {
                    type: 'success',
                    title: t('gym.challenges.published'),
                }),
                { placement: 'top-center' },
            )
            setIsPublishOpen(false)
            reload()
        } catch (error) {
            showApiErrorToast(error, t('gym.challenges.publishFailed'))
        } finally {
            inFlight.current = false
            setIsPublishSaving(false)
        }
    }, [publishing, reload, t])

    const columns: ColumnDef<ChallengeListItemDto>[] = useMemo(
        () => [
            {
                id: 'title',
                header: t('gym.challenges.name'),
                cell: ({ row }) => (
                    <span className="font-medium">{row.original.title}</span>
                ),
            },
            {
                id: 'startsAt',
                header: t('gym.challenges.starts'),
                cell: ({ row }) => showTimestamp(row.original.startsAt),
            },
            {
                id: 'endsAt',
                header: t('gym.challenges.ends'),
                cell: ({ row }) => showTimestamp(row.original.endsAt),
            },
            {
                id: 'participants',
                header: t('gym.challenges.participants'),
                cell: ({ row }) => row.original.participantCount,
            },
            {
                id: 'status',
                header: t('gym.challenges.status'),
                cell: ({ row }) => (
                    <Tag>
                        {t(`gym.challenges.statuses.${row.original.status}`)}
                    </Tag>
                ),
            },
        ],
        [t],
    )

    return {
        // Only a draft can be deleted, so `rowActions` draws that button instead of the page.
        state: { ...state, canRemove: false },
        columns,
        rowActions,
        publish: {
            challenge: publishing,
            isOpen: isPublishOpen,
            isSaving: isPublishSaving,
            close: closePublish,
            confirm: () => void confirmPublish(),
        },
        standings,
        unavailable,
    }
}
