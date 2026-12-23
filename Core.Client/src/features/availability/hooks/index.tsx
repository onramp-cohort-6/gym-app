import { useCallback, useEffect, useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import dayjs from 'dayjs'
import useListPage from '@/components/ListPage/hooks/useListPage'
import {
    PERMISSION,
    PLATFORM_ADMIN_AUTHORITY,
} from '@/domain/constants/permissions.constant'
import {
    apiAddCoachTimeOff,
    apiGetCoachAvailability,
    apiGetCoaches,
    apiRemoveCoachTimeOff,
} from '@/infrastructure/api/gym/coachApi'
import { formatTimestamp, parseTimestamp } from '@/infrastructure/api/gym/dates'
import { useSessionUser } from '@/store/authStore'
import useWeeklyHours from './useWeeklyHours'
import type { ColumnDef } from '@tanstack/react-table'
import type { CoachDto, TimeOffDto } from '@/infrastructure/api/gym/coachApi'
import type {
    AvailabilityPageState,
    TimeOffFilters,
    TimeOffFormValues,
} from '../interfaces'

/** A UTC wire timestamp shown in the viewer's local time. */
const showTimestamp = (value: string) =>
    dayjs(parseTimestamp(value)).format('D MMM YYYY, HH:mm')

export default function useAvailabilityPage(): AvailabilityPageState {
    const { t } = useTranslation()
    const authority = useSessionUser((state) => state.user.authority)
    const userId = useSessionUser((state) => state.user.userId) ?? ''
    // The API lets `services.manage` open any coach and everyone else only themselves; this only mirrors it.
    const canPickCoach = Boolean(
        authority?.includes(PERMISSION.servicesManage) ||
        authority?.includes(PLATFORM_ADMIN_AUTHORITY),
    )

    const [coaches, setCoaches] = useState<CoachDto[]>([])
    const [coachesLoading, setCoachesLoading] = useState(false)
    const [coachesFailed, setCoachesFailed] = useState(false)
    const [coachesToken, setCoachesToken] = useState(0)

    const initialFilters = useMemo<TimeOffFilters>(
        () => ({ coachId: canPickCoach ? '' : userId }),
        [canPickCoach, userId],
    )

    const labels = useMemo(
        () => ({
            add: t('availability.addTimeOff'),
            createTitle: t('availability.addTimeOff'),
            remove: t('availability.remove'),
            removeTitle: t('availability.removeTitle'),
            removeMessage: (name: string) =>
                t('availability.removeMessage', { name }),
            cancel: t('availability.cancel'),
            created: t('availability.timeOffAdded'),
            removed: t('availability.timeOffRemoved'),
            saveFailed: t('availability.timeOffSaveFailed'),
            removeFailed: t('availability.timeOffRemoveFailed'),
            loadFailed: t('availability.timeOffLoadFailed'),
            retry: t('availability.retry'),
        }),
        [t],
    )

    // The form validates before submitting, so both dates are set here.
    const addTimeOff = (coachId: string, values: TimeOffFormValues) =>
        apiAddCoachTimeOff(coachId, {
            startsAt: formatTimestamp(values.startsAt as Date),
            endsAt: formatTimestamp(values.endsAt as Date),
            reason: values.reason.trim() || null,
        })

    const [selected, setSelected] = useState(initialFilters.coachId)

    const timeOff = useListPage<TimeOffDto, TimeOffFormValues, TimeOffFilters>({
        getId: (entry) => entry.id,
        getName: (entry) => showTimestamp(entry.startsAt),
        initialFilters,
        labels,
        enabled: Boolean(selected),
        fetchPage: async ({ page = 1, pageSize = 20, filters }) => {
            // The endpoint returns every entry at once, so the page is cut here.
            const all = filters.coachId
                ? (await apiGetCoachAvailability(filters.coachId)).timeOff
                : []
            return {
                items: all.slice((page - 1) * pageSize, page * pageSize),
                page,
                pageSize,
                totalCount: all.length,
                totalPages: Math.ceil(all.length / pageSize),
            }
        },
        create: selected ? (values) => addTimeOff(selected, values) : undefined,
        remove: (entry) => apiRemoveCoachTimeOff(selected, entry.id),
    })

    const { setFilters } = timeOff
    const selectCoach = useCallback(
        (coachId: string) => {
            setSelected(coachId)
            setFilters({ coachId })
        },
        [setFilters],
    )

    useEffect(() => {
        if (!canPickCoach) return
        let cancelled = false
        setCoachesLoading(true)
        setCoachesFailed(false)
        apiGetCoaches()
            .then((loaded) => {
                if (cancelled) return
                setCoaches(loaded)
                const own = loaded.find((coach) => coach.userId === userId)
                const first = own ?? loaded[0]
                if (first) selectCoach(first.userId)
            })
            .catch(() => {
                if (!cancelled) setCoachesFailed(true)
            })
            .finally(() => {
                if (!cancelled) setCoachesLoading(false)
            })
        return () => {
            cancelled = true
        }
    }, [canPickCoach, userId, selectCoach, coachesToken])

    const weekly = useWeeklyHours(selected)

    const timeOffColumns: ColumnDef<TimeOffDto>[] = useMemo(
        () => [
            {
                id: 'startsAt',
                header: t('availability.from'),
                cell: ({ row }) => showTimestamp(row.original.startsAt),
            },
            {
                id: 'endsAt',
                header: t('availability.to'),
                cell: ({ row }) => showTimestamp(row.original.endsAt),
            },
            {
                id: 'reason',
                header: t('availability.reason'),
                cell: ({ row }) => row.original.reason ?? '—',
            },
        ],
        [t],
    )

    return {
        canPickCoach,
        coaches,
        coachesLoading,
        coachesFailed,
        reloadCoaches: () => setCoachesToken((value) => value + 1),
        coachId: selected,
        selectCoach,
        weekly,
        timeOff,
        timeOffColumns,
    }
}
