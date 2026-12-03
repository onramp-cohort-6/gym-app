import { useEffect, useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { ColumnDef } from '@tanstack/react-table'
import { Progress, Tag } from '@/kit/ui'
import { apiGetJobRuns, JobRunStatus } from '@/infrastructure/api/jobApi'
import type { JobRun, PagedJobRuns } from '@/infrastructure/api/jobApi'
import type { DateRange } from '@/utils/periodRange'
import {
    formatLocalDateTime,
    jobApiErrorMessage,
    jobDuration,
    jobStatus,
} from '@/features/jobs/hooks/jobPresentation'
import type { JobRunHistorySectionProps } from '@/features/jobs/JobDetail/sections/JobRunHistorySection/interfaces'
import useIsPhone from '@/hooks/useIsPhone'

const emptyRuns: PagedJobRuns = {
    items: [],
    page: 1,
    pageSize: 20,
    totalCount: 0,
}

export default function useJobRunHistorySection(
    props: JobRunHistorySectionProps,
) {
    const { t } = useTranslation()
    const isPhone = useIsPhone()
    const [runs, setRuns] = useState<PagedJobRuns>(emptyRuns)
    const [page, setPage] = useState(1)
    const [pageSize, setPageSize] = useState(20)
    const [status, setStatus] = useState<JobRunStatus | undefined>()
    const [range, setRange] = useState<DateRange>({ dateFrom: '', dateTo: '' })
    const [loading, setLoading] = useState(true)
    const [error, setError] = useState('')
    const [selectedRunId, setSelectedRunId] = useState<string | null>(null)

    useEffect(() => {
        let cancelled = false
        setLoading(true)
        const query = {
            page,
            pageSize,
            status,
            from: range.dateFrom || undefined,
            to: range.dateTo || undefined,
        }
        void apiGetJobRuns(props.jobKey, query)
            .then((result) => {
                if (cancelled) return
                const next = result.data ?? emptyRuns
                setRuns((current) =>
                    isPhone && page > 1
                        ? {
                              ...next,
                              items: [...current.items, ...next.items],
                          }
                        : next,
                )
                setError('')
            })
            .catch((err: unknown) => {
                if (cancelled) return
                setRuns(emptyRuns)
                setError(jobApiErrorMessage(err, t('jobs.detail.loadError')))
            })
            .finally(() => {
                if (!cancelled) setLoading(false)
            })
        return () => {
            cancelled = true
        }
    }, [props.jobKey, page, pageSize, status, range, t, isPhone])

    const columns = useMemo<ColumnDef<JobRun>[]>(
        () => [
            {
                id: 'status',
                header: t('jobs.history.status'),
                cell: ({ row }) => {
                    const info = jobStatus(row.original.status)
                    return (
                        <button
                            type="button"
                            className="min-h-10"
                            onClick={() => setSelectedRunId(row.original.id)}
                        >
                            <Tag className={info.className}>{info.label}</Tag>
                        </button>
                    )
                },
            },
            {
                accessorKey: 'scheduledAt',
                header: t('jobs.history.scheduled'),
                cell: ({ row }) =>
                    formatLocalDateTime(row.original.scheduledAt),
            },
            {
                accessorKey: 'startedAt',
                header: t('jobs.history.started'),
                cell: ({ row }) => formatLocalDateTime(row.original.startedAt),
            },
            {
                id: 'duration',
                header: t('jobs.history.duration'),
                cell: ({ row }) => jobDuration(row.original),
            },
            {
                id: 'triggeredBy',
                header: t('jobs.history.triggeredBy'),
                cell: ({ row }) =>
                    row.original.triggeredByName ??
                    (row.original.triggeredBy
                        ? row.original.triggeredBy
                        : t('jobs.history.scheduleTrigger')),
            },
            {
                id: 'progress',
                header: t('jobs.history.progress'),
                cell: ({ row }) => {
                    const run = row.original
                    if (run.status !== JobRunStatus.Running) return '—'
                    const percent = run.progressPercent ?? 0
                    return (
                        <div className="min-w-24">
                            <Progress
                                percent={percent}
                                size="sm"
                                customInfo={
                                    run.progressMessage || `${percent}%`
                                }
                            />
                        </div>
                    )
                },
            },
            {
                accessorKey: 'logCount',
                header: t('jobs.history.logs'),
            },
            {
                accessorKey: 'error',
                header: t('jobs.history.error'),
                cell: ({ row }) => (
                    <span className="whitespace-pre-wrap break-words text-red-600">
                        {row.original.error
                            ? row.original.error.length > 80
                                ? `${row.original.error.slice(0, 80)}…`
                                : row.original.error
                            : '—'}
                    </span>
                ),
            },
        ],
        [t],
    )

    return {
        runs,
        page,
        pageSize,
        status,
        range,
        loading,
        error,
        selectedRunId,
        columns,
        setPage,
        setPageSize: (size: number) => {
            setPage(1)
            setPageSize(size)
        },
        setStatus: (value: JobRunStatus | undefined) => {
            setPage(1)
            setStatus(value)
        },
        setRange: (value: DateRange) => {
            setPage(1)
            setRange(value)
        },
        openRun: (runId: string) => setSelectedRunId(runId),
        closeRun: () => setSelectedRunId(null),
    }
}
