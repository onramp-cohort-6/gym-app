import { JobLogLevel, JobRunStatus } from '@/infrastructure/api/jobApi'
import type {
    JobRun,
    JobRunLog,
    JobRunProgressEvent,
    JobRunStatusEvent,
    JobSummary,
} from '@/infrastructure/api/jobApi'
import { parseApiDate } from '@/utils/parseApiDate'
import i18n from '@/locales'

export function isJobRunLive(status: JobRunStatus | undefined): boolean {
    return status === JobRunStatus.Scheduled || status === JobRunStatus.Running
}

export function jobStatus(status?: JobRunStatus) {
    switch (status) {
        case JobRunStatus.Scheduled:
            return {
                label: i18n.t('jobs.status.scheduled'),
                className:
                    'bg-blue-100 text-blue-700 dark:bg-blue-500/20 dark:text-blue-200',
            }
        case JobRunStatus.Running:
            return {
                label: i18n.t('jobs.status.running'),
                className:
                    'bg-amber-100 text-amber-700 dark:bg-amber-500/20 dark:text-amber-200',
            }
        case JobRunStatus.Succeeded:
            return {
                label: i18n.t('jobs.status.succeeded'),
                className:
                    'bg-green-100 text-green-700 dark:bg-green-500/20 dark:text-green-200',
            }
        case JobRunStatus.Failed:
            return {
                label: i18n.t('jobs.status.failed'),
                className:
                    'bg-red-100 text-red-700 dark:bg-red-500/20 dark:text-red-200',
            }
        default:
            return {
                label: i18n.t('jobs.status.noRun'),
                className:
                    'bg-gray-100 text-gray-600 dark:bg-gray-700 dark:text-gray-300',
            }
    }
}

export function jobLogLevel(level: JobLogLevel) {
    switch (level) {
        case JobLogLevel.Debug:
            return {
                label: i18n.t('jobs.logs.debug'),
                exportLabel: 'DEBUG',
                className:
                    'bg-gray-100 text-gray-600 dark:bg-gray-700 dark:text-gray-300',
            }
        case JobLogLevel.Information:
            return {
                label: i18n.t('jobs.logs.information'),
                exportLabel: 'INFORMATION',
                className:
                    'bg-blue-100 text-blue-700 dark:bg-blue-500/20 dark:text-blue-200',
            }
        case JobLogLevel.Warning:
            return {
                label: i18n.t('jobs.logs.warning'),
                exportLabel: 'WARNING',
                className:
                    'bg-amber-100 text-amber-700 dark:bg-amber-500/20 dark:text-amber-200',
            }
        case JobLogLevel.Error:
            return {
                label: i18n.t('jobs.logs.error'),
                exportLabel: 'ERROR',
                className:
                    'bg-red-100 text-red-700 dark:bg-red-500/20 dark:text-red-200',
            }
        default:
            return {
                label: i18n.t('jobs.logs.log'),
                exportLabel: 'LOG',
                className: 'bg-gray-100 text-gray-600',
            }
    }
}

export function formatDurationMs(
    ms: number | null | undefined,
    running = false,
): string {
    if (ms === null || ms === undefined || ms < 0) return running ? '0s' : '—'
    const seconds = Math.floor(ms / 1000)
    const hours = Math.floor(seconds / 3600)
    const minutes = Math.floor((seconds % 3600) / 60)
    const rest = seconds % 60
    const parts: string[] = []
    if (hours) parts.push(`${hours}h`)
    if (minutes || hours) parts.push(`${minutes}m`)
    parts.push(`${rest}s`)
    return running ? `${parts.join(' ')}` : parts.join(' ')
}

export function jobDuration(run: JobRun, nowMs = Date.now()): string {
    const running = run.status === JobRunStatus.Running
    const start = parseApiDate(run.startedAt)
    if (running && start) {
        return formatDurationMs(nowMs - start.getTime(), true)
    }
    if (run.durationMs !== null && run.durationMs !== undefined) {
        return formatDurationMs(run.durationMs, false)
    }
    const end = parseApiDate(run.completedAt)
    if (!start) return '—'
    if (!end && run.status !== JobRunStatus.Running) return '—'
    return formatDurationMs((end?.getTime() ?? nowMs) - start.getTime(), !end)
}

export function formatLocalDateTime(value: string | null | undefined): string {
    const date = parseApiDate(value)
    return date ? date.toLocaleString() : '—'
}

export function formatLocalTime(value: string | null | undefined): string {
    const date = parseApiDate(value)
    if (!date) return '—'
    return date.toLocaleTimeString(undefined, {
        hour: '2-digit',
        minute: '2-digit',
        second: '2-digit',
        hour12: false,
    })
}

export function formatRelative(value: string | null | undefined): string {
    const date = parseApiDate(value)
    if (!date) return '—'
    const diffMs = date.getTime() - Date.now()
    const abs = Math.abs(diffMs)
    const minute = 60 * 1000
    const hour = 60 * minute
    const day = 24 * hour
    let amount: number
    let unit: Intl.RelativeTimeFormatUnit
    if (abs < minute) {
        amount = Math.max(1, Math.round(abs / 1000))
        unit = 'second'
    } else if (abs < hour) {
        amount = Math.round(abs / minute)
        unit = 'minute'
    } else if (abs < day) {
        amount = Math.round(abs / hour)
        unit = 'hour'
    } else {
        amount = Math.round(abs / day)
        unit = 'day'
    }
    return new Intl.RelativeTimeFormat(i18n.language, {
        numeric: 'always',
    }).format(diffMs >= 0 ? amount : -amount, unit)
}

export function formatSuccessRate(succeeded: number, failed: number): string {
    const completed = succeeded + failed
    if (!completed) return '—'
    return `${((succeeded / completed) * 100).toFixed(1)}%`
}

const LOG_LEVEL_EXPORT: Record<JobLogLevel, string> = {
    [JobLogLevel.Debug]: 'DEBUG',
    [JobLogLevel.Information]: 'INFORMATION',
    [JobLogLevel.Warning]: 'WARNING',
    [JobLogLevel.Error]: 'ERROR',
}

function formatExportTimestamp(value: string): string {
    const date = parseApiDate(value)
    if (!date) return value
    const yyyy = date.getUTCFullYear()
    const mm = String(date.getUTCMonth() + 1).padStart(2, '0')
    const dd = String(date.getUTCDate()).padStart(2, '0')
    const hh = String(date.getUTCHours()).padStart(2, '0')
    const min = String(date.getUTCMinutes()).padStart(2, '0')
    const ss = String(date.getUTCSeconds()).padStart(2, '0')
    const ms = String(date.getUTCMilliseconds()).padStart(3, '0')
    return `${yyyy}-${mm}-${dd} ${hh}:${min}:${ss}.${ms}Z`
}

function formatJobRunLogExportLine(log: JobRunLog): string {
    const source = log.source && log.source.trim() ? log.source : '-'
    const lines = [
        `${formatExportTimestamp(log.timestamp)} +${log.elapsedMs}ms ${LOG_LEVEL_EXPORT[log.level] ?? 'LOG'} [${source}] ${log.message}`,
    ]
    if (log.data !== null && log.data !== undefined) {
        lines.push(`  data: ${JSON.stringify(log.data)}`)
    }
    if (log.exception) {
        for (const line of log.exception.split(/\r?\n/)) {
            lines.push(`  ${line}`)
        }
    }
    return lines.join('\n')
}

export function formatJobRunLogExport(logs: JobRunLog[]): string {
    return logs.map(formatJobRunLogExportLine).join('\n')
}

export function jobApiErrorMessage(err: unknown, fallback: string): string {
    if (!(err instanceof Error) || !err.message) return fallback
    return err.message
}

export function isJobsForbidden(err: unknown): boolean {
    const message = err instanceof Error ? err.message : ''
    return (
        message.includes('Jobs.SuperAdminOnly') ||
        (err instanceof Error && err.name === 'ForbiddenError')
    )
}

export function isJobsNotFound(err: unknown): boolean {
    const message = err instanceof Error ? err.message : ''
    return (
        message.includes('Jobs.NotFound') ||
        message.includes('Jobs.RunNotFound') ||
        (err instanceof Error && err.name === 'NotFoundError')
    )
}

export function applyJobRunStatusEvent(
    jobs: JobSummary[],
    event: JobRunStatusEvent,
): JobSummary[] {
    return jobs.map((job) => {
        if (job.key !== event.jobKey && job.latestRun?.id !== event.runId) {
            return job
        }
        const latest = job.latestRun
        if (latest && latest.id === event.runId) {
            return {
                ...job,
                latestRun: {
                    ...latest,
                    status: event.status,
                    startedAt: event.startedAt ?? latest.startedAt,
                    completedAt: event.completedAt ?? latest.completedAt,
                    error: event.error,
                },
            }
        }
        if (job.key !== event.jobKey) return job
        return {
            ...job,
            latestRun: {
                id: event.runId,
                status: event.status,
                scheduledAt: event.startedAt ?? latest?.scheduledAt ?? '',
                startedAt: event.startedAt,
                completedAt: event.completedAt,
                triggeredBy: latest?.triggeredBy ?? null,
                triggeredByName: latest?.triggeredByName ?? null,
                error: event.error,
                progressPercent: latest?.progressPercent ?? null,
                processedItems: latest?.processedItems ?? null,
                totalItems: latest?.totalItems ?? null,
                progressMessage: latest?.progressMessage ?? null,
                durationMs: latest?.durationMs ?? null,
                logCount: latest?.logCount ?? 0,
            },
        }
    })
}

export function applyJobRunProgressEvent(
    jobs: JobSummary[],
    event: JobRunProgressEvent,
): JobSummary[] {
    return jobs.map((job) => {
        if (!job.latestRun || job.latestRun.id !== event.runId) return job
        return {
            ...job,
            latestRun: {
                ...job.latestRun,
                progressPercent: event.progressPercent,
                processedItems: event.processedItems,
                totalItems: event.totalItems,
                progressMessage: event.progressMessage,
            },
        }
    })
}
