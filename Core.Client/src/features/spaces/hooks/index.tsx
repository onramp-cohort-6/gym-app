import { useMemo } from 'react'
import { useTranslation } from 'react-i18next'
import Tag from '@/kit/ui/Tag'
import useListPage from '@/components/ListPage/hooks/useListPage'
import {
    apiCreateSpace,
    apiGetSpaces,
    apiUpdateSpace,
} from '@/infrastructure/api/gym/sessionsApi'
import { weekDays } from '../weekDays'
import type { ColumnDef } from '@tanstack/react-table'
import type {
    SaveSpaceRequest,
    SpaceDto,
} from '@/infrastructure/api/gym/sessionsApi'
import type { SpaceFormValues, SpacesState } from '../interfaces'

const toRequest = (values: SpaceFormValues): SaveSpaceRequest => ({
    name: values.name.trim(),
    concurrentSessions: Number(values.concurrentSessions),
    slotMinutes:
        values.slotMinutes.trim() === '' ? null : Number(values.slotMinutes),
    isActive: values.isActive,
    hours: values.hours,
})

export default function useSpaces(): SpacesState {
    const { t, i18n } = useTranslation()

    const labels = useMemo(
        () => ({
            add: t('gymSpaces.add'),
            edit: t('gymSpaces.edit'),
            cancel: t('gymSpaces.cancel'),
            save: t('gymSpaces.save'),
            createTitle: t('gymSpaces.createTitle'),
            editTitle: t('gymSpaces.editTitle'),
            created: t('gymSpaces.created'),
            updated: t('gymSpaces.updated'),
            saveFailed: t('gymSpaces.saveFailed'),
            loadFailed: t('gymSpaces.loadFailed'),
            retry: t('gymSpaces.retry'),
        }),
        [t],
    )

    const state = useListPage<SpaceDto, SpaceFormValues>({
        getId: (space) => space.id,
        getName: (space) => space.name,
        labels,
        // The route is not paged, so the page is cut here.
        fetchPage: async ({ page = 1, pageSize = 20 }) => {
            const all = await apiGetSpaces()
            const start = (page - 1) * pageSize
            return {
                items: all.slice(start, start + pageSize),
                page,
                pageSize,
                totalCount: all.length,
                totalPages: Math.ceil(all.length / pageSize),
            }
        },
        create: (values) => apiCreateSpace(toRequest(values)),
        update: (space, values) => apiUpdateSpace(space.id, toRequest(values)),
    })

    const columns: ColumnDef<SpaceDto>[] = useMemo(() => {
        const days = weekDays(i18n.language)
        return [
            {
                id: 'name',
                header: t('gymSpaces.name'),
                cell: ({ row }) => (
                    <span className="font-medium text-sm">
                        {row.original.name}
                    </span>
                ),
            },
            {
                id: 'hours',
                header: t('gymSpaces.hours'),
                cell: ({ row }) => {
                    const { hours } = row.original
                    if (hours.length === 0) return t('gymSpaces.closed')
                    return days.map((day) => {
                        const ranges = hours
                            .filter((h) => h.dayOfWeek === day.value)
                            .sort((a, b) => a.opensAt.localeCompare(b.opensAt))
                        if (ranges.length === 0) return null
                        return (
                            <div key={day.value} className="flex gap-2">
                                <span className="min-w-12">{day.label}</span>
                                <span dir="ltr">
                                    {ranges
                                        .map(
                                            (h) => `${h.opensAt}–${h.closesAt}`,
                                        )
                                        .join(', ')}
                                </span>
                            </div>
                        )
                    })
                },
            },
            {
                id: 'concurrent',
                header: t('gymSpaces.concurrent'),
                cell: ({ row }) => row.original.concurrentSessions,
            },
            {
                id: 'slot',
                header: t('gymSpaces.slot'),
                cell: ({ row }) =>
                    row.original.slotMinutes === null
                        ? t('gymSpaces.anyLength')
                        : t('gymSpaces.minutes', {
                              count: row.original.slotMinutes,
                          }),
            },
            {
                id: 'status',
                header: t('gymSpaces.status'),
                cell: ({ row }) => (
                    <Tag>
                        {row.original.isActive
                            ? t('gymSpaces.active')
                            : t('gymSpaces.inactive')}
                    </Tag>
                ),
            },
        ]
    }, [t, i18n.language])

    return { state, columns }
}
