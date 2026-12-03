import { useEffect, useMemo, useRef, useState } from 'react'
import { useNavigate } from 'react-router'
import * as signalR from '@microsoft/signalr'
import { useTranslation } from 'react-i18next'
import { ForbiddenError, UnauthorizedError } from '@/core'
import { Notification, toast } from '@/kit/ui'
import { useSessionUser } from '@/store/authStore'
import {
    apiGetJobs,
    apiTriggerJob,
    JobRunStatus,
} from '@/infrastructure/api/jobApi'
import type {
    JobRunProgressEvent,
    JobRunStatusEvent,
    JobSummary,
} from '@/infrastructure/api/jobApi'
import { computeDateRange } from '@/utils/periodRange'
import type { DateRange, PeriodPreset } from '@/utils/periodRange'
import type { JobsKpis } from '@/features/jobs/interfaces'
import {
    applyJobRunProgressEvent,
    applyJobRunStatusEvent,
    jobApiErrorMessage,
} from '@/features/jobs/hooks/jobPresentation'
import { createJobsHubConnection } from '@/hooks/useJobRunStream'

const SAFETY_POLL_MS = 30_000

export default function useJobsPage() {
    const { t } = useTranslation()
    const navigate = useNavigate()
    const signedIn = useSessionUser((s) => s.session.signedIn)
    const [jobs, setJobs] = useState<JobSummary[]>([])
    const [period, setPeriod] = useState<PeriodPreset>('monthly')
    const [lastNMonths, setLastNMonths] = useState<number | undefined>()
    const [range, setRange] = useState(() => computeDateRange('monthly'))
    const [loading, setLoading] = useState(true)
    const [error, setError] = useState('')
    const [forbidden, setForbidden] = useState(false)
    const [refreshVersion, setRefreshVersion] = useState(0)
    const [triggerTarget, setTriggerTarget] = useState<JobSummary | null>(null)
    const [triggering, setTriggering] = useState(false)
    const triggerInFlight = useRef(false)
    const invalidRange = Boolean(
        range.dateFrom && range.dateTo && range.dateFrom > range.dateTo,
    )

    useEffect(() => {
        if (invalidRange || !signedIn) {
            setLoading(false)
            return
        }
        let cancelled = false
        let timer: ReturnType<typeof setTimeout> | undefined
        setLoading(true)
        setError('')
        setForbidden(false)
        const query = {
            from: range.dateFrom || undefined,
            to: range.dateTo || undefined,
        }
        const load = async (showSpinner: boolean) => {
            if (cancelled) return
            if (document.visibilityState === 'hidden') {
                timer = setTimeout(() => {
                    void load(false)
                }, SAFETY_POLL_MS)
                return
            }
            if (showSpinner) setLoading(true)
            let retry = true
            try {
                const jobResult = await apiGetJobs(query)
                if (cancelled) return
                setJobs(jobResult.data ?? [])
                setError('')
            } catch (err) {
                if (cancelled) return
                retry = !(
                    err instanceof ForbiddenError ||
                    err instanceof UnauthorizedError
                )
                setForbidden(!retry)
                if (!retry) setJobs([])
                setError(jobApiErrorMessage(err, t('jobs.list.loadError')))
            } finally {
                if (!cancelled) {
                    setLoading(false)
                    if (retry) {
                        timer = setTimeout(() => {
                            void load(false)
                        }, SAFETY_POLL_MS)
                    }
                }
            }
        }
        void load(true)
        return () => {
            cancelled = true
            clearTimeout(timer)
        }
    }, [range, refreshVersion, invalidRange, signedIn, t])

    useEffect(() => {
        if (!signedIn || forbidden) return
        const connection = createJobsHubConnection()
        const join = async () => {
            if (connection.state !== signalR.HubConnectionState.Connected)
                return
            await connection.invoke('JoinJobs')
        }
        connection.on('job.run.status', (event: JobRunStatusEvent) => {
            setJobs((prev) => applyJobRunStatusEvent(prev, event))
        })
        connection.on('job.run.progress', (event: JobRunProgressEvent) => {
            setJobs((prev) => applyJobRunProgressEvent(prev, event))
        })
        connection.onreconnected(() => {
            void join()
        })
        connection
            .start()
            .then(() => join())
            .catch(() => {
                // Hub unavailable — the 30s safety refetch still covers the list.
            })
        return () => {
            connection.stop().catch(() => {})
        }
    }, [signedIn, forbidden])

    const kpis = useMemo<JobsKpis>(() => {
        const succeeded = jobs.reduce((sum, job) => sum + job.succeededRuns, 0)
        const failed = jobs.reduce((sum, job) => sum + job.failedRuns, 0)
        return {
            activeJobs: jobs.length,
            runningNow: jobs.filter(
                (job) => job.latestRun?.status === JobRunStatus.Running,
            ).length,
            failedJobs: jobs.filter((job) => job.failedRuns > 0).length,
            successRate:
                succeeded + failed
                    ? (succeeded / (succeeded + failed)) * 100
                    : null,
        }
    }, [jobs])

    const changeRange = (value: DateRange) => {
        setRange(value)
    }
    const changePeriod = (
        value: PeriodPreset,
        months: number | undefined,
        computed: DateRange | null,
    ) => {
        setPeriod(value)
        setLastNMonths(months)
        if (computed) changeRange(computed)
    }
    const closeTrigger = () => {
        if (!triggerInFlight.current) setTriggerTarget(null)
    }
    const confirmTrigger = async () => {
        if (!triggerTarget || triggerInFlight.current || forbidden) return
        triggerInFlight.current = true
        setTriggering(true)
        try {
            const result = await apiTriggerJob(triggerTarget.key)
            const runId = result.data?.runId
            setTriggerTarget(null)
            setRefreshVersion((prev) => prev + 1)
            toast.push(
                <Notification
                    title={t('jobs.list.queuedTitle')}
                    type="success"
                />,
                { placement: 'top-center' },
            )
            if (runId) {
                navigate(
                    `/jobs/${encodeURIComponent(triggerTarget.key)}/runs/${runId}`,
                )
            }
        } catch (err) {
            toast.push(
                <Notification
                    title={t('jobs.list.queueErrorTitle')}
                    type="danger"
                >
                    {jobApiErrorMessage(err, t('jobs.list.tryAgain'))}
                </Notification>,
                { placement: 'top-center' },
            )
        } finally {
            triggerInFlight.current = false
            setTriggering(false)
        }
    }

    return {
        jobs,
        kpis,
        loading,
        forbidden,
        period,
        lastNMonths,
        range,
        error: invalidRange ? t('jobs.list.invalidRange') : error,
        triggerTarget,
        triggering,
        changeRange,
        changePeriod,
        openTrigger: setTriggerTarget,
        closeTrigger,
        confirmTrigger,
        refresh: () => setRefreshVersion((prev) => prev + 1),
        openJob: (job: JobSummary) =>
            navigate(`/jobs/${encodeURIComponent(job.key)}`),
        editJob: (job: JobSummary) =>
            navigate(`/jobs/${encodeURIComponent(job.key)}?editSchedule=1`),
    }
}
