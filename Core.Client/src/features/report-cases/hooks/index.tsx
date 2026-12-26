import { useCallback, useMemo } from 'react'
import { useTranslation } from 'react-i18next'
import { PiEyeDuotone } from 'react-icons/pi'
import Button from '@/kit/ui/Button'
import Tooltip from '@/kit/ui/Tooltip'
import useListPage from '@/components/ListPage/hooks/useListPage'
import { apiGetReportCases } from '@/infrastructure/api/gym/reportApi'
import { parseTimestamp } from '@/infrastructure/api/gym/dates'
import CaseStatusTag from '../sections/CaseStatusTag'
import useReportCaseDetail from './useReportCaseDetail'
import type { ColumnDef } from '@tanstack/react-table'
import type { ReportCaseRowDto } from '@/infrastructure/api/gym/reportApi'
import type { ReportCaseFilters, ReportCasesState } from '../interfaces'

const INITIAL_FILTERS: ReportCaseFilters = { status: '', targetType: '' }

const STATUSES = ['Open', 'InReview', 'Resolved', 'Dismissed'] as const
const TARGET_TYPES = ['Post', 'Comment', 'Message'] as const

export default function useReportCases(): ReportCasesState {
    const { t, i18n } = useTranslation()

    const labels = useMemo(
        () => ({
            editTitle: t('reportCases.detailTitle'),
            loadFailed: t('reportCases.loadFailed'),
            retry: t('reportCases.retry'),
        }),
        [t],
    )

    const state = useListPage<ReportCaseRowDto, never, ReportCaseFilters>({
        getId: (row) => row.id,
        getName: (row) => row.reportedUser.displayName,
        initialFilters: INITIAL_FILTERS,
        labels,
        fetchPage: ({ page, pageSize, filters }) =>
            apiGetReportCases({
                page,
                pageSize,
                status: filters.status || undefined,
                targetType: filters.targetType || undefined,
            }),
    })

    const { openEdit, close } = state.drawer
    const openId = state.drawer.isOpen ? state.drawer.item?.id : undefined
    const detail = useReportCaseDetail(openId, close, state.list.reload)

    const rowActions = useCallback(
        (row: ReportCaseRowDto) => (
            <Tooltip title={t('reportCases.view')}>
                <Button
                    size="sm"
                    variant="plain"
                    icon={<PiEyeDuotone />}
                    aria-label={t('reportCases.view')}
                    onClick={() => openEdit(row)}
                />
            </Tooltip>
        ),
        [t, openEdit],
    )

    const columns: ColumnDef<ReportCaseRowDto>[] = useMemo(() => {
        const dates = new Intl.DateTimeFormat(i18n.language, {
            dateStyle: 'medium',
            timeStyle: 'short',
        })
        return [
            {
                id: 'member',
                header: t('reportCases.member'),
                cell: ({ row }) => (
                    <span className="font-medium text-sm">
                        {row.original.reportedUser.displayName}
                    </span>
                ),
            },
            {
                id: 'type',
                header: t('reportCases.type'),
                cell: ({ row }) =>
                    t(`reportCases.types.${row.original.targetType}`),
            },
            {
                id: 'preview',
                header: t('reportCases.preview'),
                cell: ({ row }) => (
                    <span className="block max-w-xs truncate" dir="auto">
                        {row.original.preview.textCopy ??
                            t('reportCases.noText')}
                    </span>
                ),
            },
            {
                id: 'reports',
                header: t('reportCases.reportCount'),
                cell: ({ row }) => row.original.reportCount,
            },
            {
                id: 'firstReported',
                header: t('reportCases.firstReported'),
                cell: ({ row }) =>
                    dates.format(parseTimestamp(row.original.firstReportedAt)),
            },
            {
                id: 'status',
                header: t('reportCases.status'),
                cell: ({ row }) => (
                    <CaseStatusTag status={row.original.status} />
                ),
            },
        ]
    }, [t, i18n.language])

    const statusOptions = useMemo(
        () => [
            { value: '' as const, label: t('reportCases.allStatuses') },
            ...STATUSES.map((value) => ({
                value,
                label: t(`reportCases.statuses.${value}`),
            })),
        ],
        [t],
    )
    const typeOptions = useMemo(
        () => [
            { value: '' as const, label: t('reportCases.allTypes') },
            ...TARGET_TYPES.map((value) => ({
                value,
                label: t(`reportCases.types.${value}`),
            })),
        ],
        [t],
    )

    return { state, columns, rowActions, detail, statusOptions, typeOptions }
}
