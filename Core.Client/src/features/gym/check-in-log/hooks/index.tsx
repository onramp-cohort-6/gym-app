import { useMemo } from 'react'
import { useTranslation } from 'react-i18next'
import useListPage from '@/components/ListPage/hooks/useListPage'
import Tag from '@/kit/ui/Tag'
import useUnavailable from '@/features/gym/shared/useUnavailable'
import { parseTimestamp } from '@/infrastructure/api/gym/dates'
import {
    apiCorrectCheckIn,
    apiGetCheckInLog,
} from '@/infrastructure/api/gym/checkInLogApi'
import { inputDate, toGymDate } from '../dates'
import type { ColumnDef } from '@tanstack/react-table'
import type { StaffCheckInDto } from '@/infrastructure/api/gym/checkInLogApi'
import type {
    CheckInLogFilters,
    CheckInLogState,
    CorrectionValues,
} from '../interfaces'

/** `ddMMyyyy` to `dd/MM/yyyy` for display. */
const showGymDate = (value: string) =>
    `${value.slice(0, 2)}/${value.slice(2, 4)}/${value.slice(4)}`

const rangeIsValid = ({ from, to }: CheckInLogFilters) =>
    Boolean(from) && Boolean(to) && from <= to

export default function useCheckInLog(): CheckInLogState {
    const { t } = useTranslation()
    const { unavailable, track } = useUnavailable()
    const today = inputDate()

    const initialFilters = useMemo<CheckInLogFilters>(
        () => ({ from: inputDate(6), to: inputDate(), method: '', status: '' }),
        [],
    )

    const labels = useMemo(
        () => ({
            add: t('gym.checkIn.addCorrection'),
            createTitle: t('gym.checkIn.addCorrection'),
            created: t('gym.checkIn.corrected'),
            saveFailed: t('gym.checkIn.saveFailed'),
            save: t('gym.checkIn.save'),
            cancel: t('gym.checkIn.cancel'),
        }),
        [t],
    )

    const state = useListPage<
        StaffCheckInDto,
        CorrectionValues,
        CheckInLogFilters
    >({
        getId: (row) => row.id,
        getName: (row) => row.memberName,
        initialFilters,
        labels,
        fetchPage: async ({ page, pageSize, filters }) => {
            if (!rangeIsValid(filters)) {
                return {
                    items: [],
                    page: 1,
                    pageSize: pageSize ?? 20,
                    totalCount: 0,
                    totalPages: 0,
                }
            }
            return track(
                apiGetCheckInLog({
                    from: toGymDate(filters.from),
                    to: toGymDate(filters.to),
                    page,
                    pageSize,
                    method: filters.method || undefined,
                    status: filters.status || undefined,
                }),
            )
        },
        create: (values) =>
            apiCorrectCheckIn({
                userId: values.userId,
                localDate: toGymDate(values.date),
                reason: values.reason.trim(),
            }),
    })

    const columns: ColumnDef<StaffCheckInDto>[] = useMemo(
        () => [
            {
                id: 'checkedInAt',
                header: t('gym.checkIn.time'),
                cell: ({ row }) =>
                    parseTimestamp(row.original.checkedInAt).toLocaleString(),
            },
            {
                id: 'member',
                header: t('gym.checkIn.member'),
                cell: ({ row }) => (
                    <span className="font-medium">
                        {row.original.memberName}
                    </span>
                ),
            },
            {
                id: 'localDate',
                header: t('gym.checkIn.day'),
                cell: ({ row }) => showGymDate(row.original.localDate),
            },
            {
                id: 'method',
                header: t('gym.checkIn.method'),
                cell: ({ row }) => (
                    <Tag>{t(`gym.checkIn.methods.${row.original.method}`)}</Tag>
                ),
            },
            {
                id: 'status',
                header: t('gym.checkIn.status'),
                cell: ({ row }) => (
                    <div className="flex flex-col gap-1">
                        <Tag>
                            {t(`gym.checkIn.statuses.${row.original.status}`)}
                        </Tag>
                        {row.original.refusalReason && (
                            <span className="text-xs text-gray-500">
                                {t(
                                    `gym.checkIn.refusals.${row.original.refusalReason}`,
                                )}
                            </span>
                        )}
                    </div>
                ),
            },
            {
                id: 'distance',
                header: t('gym.checkIn.distance'),
                cell: ({ row }) =>
                    row.original.distanceMeters === null
                        ? '—'
                        : t('gym.checkIn.meters', {
                              count: row.original.distanceMeters,
                          }),
            },
            {
                id: 'correction',
                header: t('gym.checkIn.correction'),
                cell: ({ row }) =>
                    row.original.correctedByName ? (
                        <div className="flex flex-col">
                            <span className="text-sm">
                                {row.original.correctedByName}
                            </span>
                            <span className="text-xs text-gray-500">
                                {row.original.correctionReason}
                            </span>
                        </div>
                    ) : (
                        '—'
                    ),
            },
        ],
        [t],
    )

    return { state, columns, unavailable, today }
}
