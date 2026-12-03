import { useEffect, useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { ColumnDef } from '@tanstack/react-table'
import { Button, Tag, Tooltip } from '@/kit/ui'
import { PiEyeDuotone, PiPencilDuotone, PiPlayDuotone } from 'react-icons/pi'
import type { JobSummary } from '@/infrastructure/api/jobApi'
import { JobRunStatus } from '@/infrastructure/api/jobApi'
import {
    formatLocalDateTime,
    formatRelative,
    formatSuccessRate,
    jobStatus,
} from '@/features/jobs/hooks/jobPresentation'
import type { JobsTableSectionProps } from '@/features/jobs/sections/JobsTableSection/interfaces'
import useIsPhone from '@/hooks/useIsPhone'

export default function useJobsTableSection(props: JobsTableSectionProps) {
    const { t } = useTranslation()
    const isPhone = useIsPhone()
    const { jobs, disabled, triggering, onOpen, onEdit, onTrigger } = props
    const [pageIndex, setPageIndex] = useState(1)
    const [pageSize, setPageSize] = useState(10)

    const paginatedJobs = jobs.slice(
        isPhone ? 0 : (pageIndex - 1) * pageSize,
        pageIndex * pageSize,
    )

    // Step back a page when a refetch shrinks the list below the current one.
    useEffect(() => {
        const lastPage = Math.max(1, Math.ceil(jobs.length / pageSize))
        if (pageIndex > lastPage) setPageIndex(lastPage)
    }, [jobs.length, pageIndex, pageSize])

    const changePageSize = (size: number) => {
        setPageSize(size)
        setPageIndex(1)
    }

    const columns = useMemo<ColumnDef<JobSummary>[]>(
        () => [
            {
                accessorKey: 'name',
                header: t('jobs.list.colName'),
                cell: ({ row }) => (
                    <button
                        type="button"
                        className="text-start font-medium text-primary hover:underline"
                        onClick={() => onOpen(row.original)}
                    >
                        {row.original.name}
                    </button>
                ),
            },
            {
                accessorKey: 'description',
                header: t('jobs.list.colDescription'),
                cell: ({ row }) => (
                    <span className="text-sm text-gray-500">
                        {row.original.description}
                    </span>
                ),
            },
            {
                id: 'schedule',
                header: t('jobs.list.colSchedule'),
                cell: ({ row }) => (
                    <span className="text-sm">
                        {row.original.cronDescription ||
                            row.original.cronExpression}
                    </span>
                ),
            },
            {
                id: 'nextRun',
                header: t('jobs.list.colNextRun'),
                cell: ({ row }) => {
                    const job = row.original
                    if (!job.nextRunAt)
                        return <span className="text-sm text-gray-400">—</span>
                    return (
                        <Tooltip title={formatLocalDateTime(job.nextRunAt)}>
                            <span className="text-sm text-gray-500">
                                {formatRelative(job.nextRunAt)}
                            </span>
                        </Tooltip>
                    )
                },
            },
            {
                id: 'enabled',
                header: t('jobs.list.colEnabled'),
                cell: ({ row }) => (
                    <Tag
                        className={
                            row.original.isEnabled
                                ? 'bg-emerald-100 text-emerald-700'
                                : 'bg-gray-100 text-gray-600'
                        }
                    >
                        {row.original.isEnabled
                            ? t('jobs.list.enabled')
                            : t('jobs.list.disabled')}
                    </Tag>
                ),
            },
            {
                id: 'lastRun',
                header: t('jobs.list.colLastRun'),
                cell: ({ row }) =>
                    formatLocalDateTime(
                        row.original.latestRun?.startedAt ??
                            row.original.latestRun?.scheduledAt,
                    ),
            },
            {
                id: 'status',
                header: t('jobs.list.colStatus'),
                cell: ({ row }) => {
                    const status = jobStatus(row.original.latestRun?.status)
                    return (
                        <Tag className={status.className}>{status.label}</Tag>
                    )
                },
            },
            {
                id: 'successRate',
                header: t('jobs.list.colSuccessRate'),
                cell: ({ row }) => {
                    const job = row.original
                    return (
                        <span
                            title={t('jobs.list.successRateTitle', {
                                succeeded: job.succeededRuns,
                                failed: job.failedRuns,
                                total: job.totalRuns,
                            })}
                        >
                            {formatSuccessRate(
                                job.succeededRuns,
                                job.failedRuns,
                            )}
                        </span>
                    )
                },
            },
            {
                id: 'actions',
                header: '',
                cell: ({ row }) => (
                    <div className="flex items-center gap-1">
                        <Tooltip title={t('jobs.list.viewTooltip')}>
                            <Button
                                aria-label={t('jobs.list.viewTooltip')}
                                size="sm"
                                variant="plain"
                                icon={<PiEyeDuotone />}
                                onClick={() => onOpen(row.original)}
                            />
                        </Tooltip>
                        <Tooltip title={t('jobs.list.editTooltip')}>
                            <Button
                                aria-label={t('jobs.list.editTooltip')}
                                size="sm"
                                variant="plain"
                                icon={<PiPencilDuotone />}
                                onClick={() => onEdit(row.original)}
                            />
                        </Tooltip>
                        <Tooltip title={t('jobs.list.runTooltip')}>
                            <Button
                                aria-label={t('jobs.list.runTooltip')}
                                size="sm"
                                variant="plain"
                                customColorClass={() =>
                                    'text-emerald-500 hover:text-emerald-600 hover:bg-emerald-50'
                                }
                                disabled={
                                    disabled ||
                                    triggering ||
                                    row.original.latestRun?.status ===
                                        JobRunStatus.Running ||
                                    row.original.latestRun?.status ===
                                        JobRunStatus.Scheduled
                                }
                                icon={<PiPlayDuotone />}
                                onClick={() => onTrigger(row.original)}
                            />
                        </Tooltip>
                    </div>
                ),
            },
        ],
        [disabled, triggering, onOpen, onEdit, onTrigger, t],
    )

    return {
        columns,
        paginatedJobs,
        pagination: { pageIndex, pageSize, total: jobs.length },
        changePage: setPageIndex,
        changePageSize,
    }
}
