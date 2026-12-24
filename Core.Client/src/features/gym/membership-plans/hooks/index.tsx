import { createElement, useCallback, useMemo, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { PiArchiveDuotone } from 'react-icons/pi'
import useListPage from '@/components/ListPage/hooks/useListPage'
import { showMoney } from '@/features/gym/members/format'
import useGymCurrency from '@/features/gym/shared/useGymCurrency'
import useUnavailable from '@/features/gym/shared/useUnavailable'
import { Notification, toast } from '@/kit/ui'
import Button from '@/kit/ui/Button'
import Tag from '@/kit/ui/Tag'
import Tooltip from '@/kit/ui/Tooltip'
import {
    apiArchiveMembershipPlan,
    apiCreateMembershipPlan,
    apiGetMembershipPlans,
    apiUpdateMembershipPlan,
} from '@/infrastructure/api/gym/membershipApi'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import type { ColumnDef } from '@tanstack/react-table'
import type {
    CreateMembershipPlanRequest,
    MembershipPlanDto,
} from '@/infrastructure/api/gym/membershipApi'
import type { MembershipPlansState } from '../interfaces'

export default function useMembershipPlans(): MembershipPlansState {
    const { t } = useTranslation()
    const { unavailable, track } = useUnavailable()
    const currency = useGymCurrency()
    const [archiving, setArchiving] = useState<MembershipPlanDto | null>(null)
    const [isArchiveOpen, setIsArchiveOpen] = useState(false)
    const [isArchiveSaving, setIsArchiveSaving] = useState(false)
    const inFlight = useRef(false)

    const labels = useMemo(
        () => ({
            add: t('gym.plans.add'),
            edit: t('gym.plans.edit'),
            searchPlaceholder: t('gym.plans.search'),
            createTitle: t('gym.plans.add'),
            editTitle: t('gym.plans.edit'),
            created: t('gym.plans.created'),
            updated: t('gym.plans.updated'),
            saveFailed: t('gym.plans.saveFailed'),
            loadFailed: t('gym.plans.loadFailed'),
            retry: t('gym.plans.retry'),
        }),
        [t],
    )

    const state = useListPage<MembershipPlanDto, CreateMembershipPlanRequest>({
        getId: (plan) => plan.id,
        getName: (plan) => plan.name,
        labels,
        // The endpoint returns every plan at once, so search and paging happen here. Archived plans come last.
        fetchPage: async ({ page = 1, pageSize = 20, search }) => {
            const all = await track(apiGetMembershipPlans())
            const term = search?.trim().toLowerCase() ?? ''
            const matching = all
                .filter((plan) => plan.name.toLowerCase().includes(term))
                .sort(
                    (a, b) =>
                        Number(b.isActive) - Number(a.isActive) ||
                        a.sortOrder - b.sortOrder,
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
        create: apiCreateMembershipPlan,
        update: (plan, values) => apiUpdateMembershipPlan(plan.id, values),
    })
    const { reload } = state.list

    const rowActions = useCallback(
        (plan: MembershipPlanDto) =>
            plan.isActive && (
                <Tooltip title={t('gym.plans.archive')}>
                    <Button
                        size="sm"
                        variant="plain"
                        icon={<PiArchiveDuotone />}
                        aria-label={t('gym.plans.archive')}
                        onClick={() => {
                            setArchiving(plan)
                            setIsArchiveOpen(true)
                        }}
                    />
                </Tooltip>
            ),
        [t],
    )

    const closeArchive = useCallback(() => {
        if (!inFlight.current) setIsArchiveOpen(false)
    }, [])

    const confirmArchive = useCallback(async () => {
        if (!archiving || inFlight.current) return
        inFlight.current = true
        setIsArchiveSaving(true)
        try {
            await apiArchiveMembershipPlan(archiving.id)
            toast.push(
                createElement(Notification, {
                    type: 'success',
                    title: t('gym.plans.archived'),
                }),
                { placement: 'top-center' },
            )
            setIsArchiveOpen(false)
            reload()
        } catch (error) {
            showApiErrorToast(error, t('gym.plans.archiveFailed'))
        } finally {
            inFlight.current = false
            setIsArchiveSaving(false)
        }
    }, [archiving, reload, t])

    const columns: ColumnDef<MembershipPlanDto>[] = useMemo(
        () => [
            {
                id: 'name',
                header: t('gym.plans.name'),
                cell: ({ row }) => (
                    <div>
                        <div className="font-medium">{row.original.name}</div>
                        <div>{row.original.description}</div>
                    </div>
                ),
            },
            {
                id: 'duration',
                header: t('gym.plans.duration'),
                cell: ({ row }) =>
                    t('gym.plans.days', { days: row.original.durationDays }),
            },
            {
                id: 'price',
                header: t('gym.plans.price'),
                cell: ({ row }) => (
                    <span dir="ltr">
                        {showMoney(row.original.price, currency)}
                    </span>
                ),
            },
            {
                id: 'sortOrder',
                header: t('gym.plans.sortOrder'),
                cell: ({ row }) => row.original.sortOrder,
            },
            {
                id: 'status',
                header: t('gym.plans.status'),
                cell: ({ row }) => (
                    <Tag>
                        {t(
                            row.original.isActive
                                ? 'gym.plans.statusActive'
                                : 'gym.plans.statusArchived',
                        )}
                    </Tag>
                ),
            },
        ],
        [t, currency],
    )

    return {
        state,
        columns,
        rowActions,
        archive: {
            plan: archiving,
            isOpen: isArchiveOpen,
            isSaving: isArchiveSaving,
            close: closeArchive,
            confirm: () => void confirmArchive(),
        },
        currency,
        unavailable,
    }
}
