import { useCallback, useEffect, useState } from 'react'
import { useNavigate, useParams, useSearchParams } from 'react-router'
import { useTranslation } from 'react-i18next'
import { Notification, toast } from '@/kit/ui'
import { ForbiddenError, NotFoundError, UnauthorizedError } from '@/core'
import {
    apiGetJob,
    apiTriggerJob,
    apiUpdateJobSchedule,
    browserTimeZone,
} from '@/infrastructure/api/jobApi'
import type { JobDetail } from '@/infrastructure/api/jobApi'
import {
    isJobsForbidden,
    isJobsNotFound,
    jobApiErrorMessage,
} from '@/features/jobs/hooks/jobPresentation'

export default function useJobDetailPage() {
    const { t } = useTranslation()
    const navigate = useNavigate()
    const { key } = useParams<{ key: string }>()
    const [searchParams, setSearchParams] = useSearchParams()
    const [job, setJob] = useState<JobDetail | null>(null)
    const [loading, setLoading] = useState(true)
    const [error, setError] = useState('')
    const [forbidden, setForbidden] = useState(false)
    const [notFound, setNotFound] = useState(false)
    const [pendingCron, setPendingCron] = useState<string | null>(null)
    const [retentionDays, setRetentionDays] = useState(30)
    const [maxLogLines, setMaxLogLines] = useState(20000)
    const [saving, setSaving] = useState(false)
    const [toggling, setToggling] = useState(false)
    const [triggering, setTriggering] = useState(false)
    const [scheduleError, setScheduleError] = useState('')
    const [builderOpen, setBuilderOpen] = useState(false)

    const load = useCallback(async () => {
        if (!key) {
            setNotFound(true)
            setLoading(false)
            return
        }
        setLoading(true)
        setError('')
        setForbidden(false)
        setNotFound(false)
        try {
            const result = await apiGetJob(key)
            const detail = result.data
            if (!detail) {
                setNotFound(true)
                setJob(null)
                return
            }
            setJob(detail)
            setRetentionDays(detail.logRetentionDays)
            setMaxLogLines(detail.maxLogLinesPerRun)
            setPendingCron(null)
            setScheduleError('')
        } catch (err) {
            setForbidden(isJobsForbidden(err) || err instanceof ForbiddenError)
            setNotFound(isJobsNotFound(err) || err instanceof NotFoundError)
            if (err instanceof UnauthorizedError) {
                setError(jobApiErrorMessage(err, t('jobs.detail.loadError')))
            } else {
                setError(jobApiErrorMessage(err, t('jobs.detail.loadError')))
            }
            setJob(null)
        } finally {
            setLoading(false)
        }
    }, [key, t])

    useEffect(() => {
        void load()
    }, [load])

    // The Jobs list's Edit action links here with ?editSchedule=1 — open the
    // Cron Builder once the job's loaded, then drop the param so a refresh
    // doesn't reopen it (same convention as Expenses' ?action=add).
    useEffect(() => {
        if (job && searchParams.get('editSchedule') === '1') {
            setBuilderOpen(true)
            const next = new URLSearchParams(searchParams)
            next.delete('editSchedule')
            setSearchParams(next, { replace: true })
        }
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [job])

    const saveSchedule = async (
        patch: Partial<{
            cronExpression: string
            isEnabled: boolean
            logRetentionDays: number
            maxLogLinesPerRun: number
        }>,
        source: 'toggle' | 'save',
    ): Promise<boolean> => {
        if (!job) return false
        const request = {
            cronExpression: patch.cronExpression ?? job.cronExpression,
            timeZoneId: browserTimeZone(),
            isEnabled: patch.isEnabled ?? job.isEnabled,
            logRetentionDays: patch.logRetentionDays ?? retentionDays,
            maxLogLinesPerRun: patch.maxLogLinesPerRun ?? maxLogLines,
        }
        if (source === 'toggle') setToggling(true)
        else setSaving(true)
        setScheduleError('')
        try {
            const result = await apiUpdateJobSchedule(job.key, request)
            const detail = result.data
            if (detail) {
                setJob(detail)
                setRetentionDays(detail.logRetentionDays)
                setMaxLogLines(detail.maxLogLinesPerRun)
                if (patch.cronExpression) setPendingCron(null)
                toast.push(
                    <Notification
                        title={
                            source === 'toggle'
                                ? t('jobs.detail.enabledUpdated')
                                : t('jobs.detail.saved')
                        }
                        type="success"
                    />,
                    { placement: 'top-center' },
                )
            }
            return true
        } catch (err) {
            const message = jobApiErrorMessage(err, t('jobs.detail.saveError'))
            setScheduleError(message)
            return false
        } finally {
            setToggling(false)
            setSaving(false)
        }
    }

    const toggleEnabled = (checked: boolean) => {
        void saveSchedule({ isEnabled: checked }, 'toggle')
    }

    const savePending = () => {
        void saveSchedule(
            {
                cronExpression: pendingCron ?? job?.cronExpression,
                logRetentionDays: retentionDays,
                maxLogLinesPerRun: maxLogLines,
            },
            'save',
        )
    }

    const trigger = async () => {
        if (!job || triggering) return
        setTriggering(true)
        try {
            const result = await apiTriggerJob(job.key)
            const runId = result.data?.runId
            toast.push(
                <Notification
                    title={t('jobs.list.queuedTitle')}
                    type="success"
                />,
                { placement: 'top-center' },
            )
            if (runId) {
                navigate(`/jobs/${encodeURIComponent(job.key)}/runs/${runId}`)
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
            setTriggering(false)
        }
    }

    return {
        key,
        job,
        loading,
        error,
        forbidden,
        notFound,
        pendingCron,
        retentionDays,
        maxLogLines,
        saving,
        toggling,
        triggering,
        scheduleError,
        builderOpen,
        unsaved: pendingCron !== null && pendingCron !== job?.cronExpression,
        setRetentionDays,
        setMaxLogLines,
        setBuilderOpen,
        openBuilder: () => {
            setScheduleError('')
            setBuilderOpen(true)
        },
        // "Use expression" saves straight away (with the dialog's button
        // spinning) instead of only staging the cron; on failure the dialog
        // stays open with the error and the cron stays pending for Save.
        useExpression: async (expression: string) => {
            setPendingCron(expression)
            const saved = await saveSchedule(
                {
                    cronExpression: expression,
                    logRetentionDays: retentionDays,
                    maxLogLinesPerRun: maxLogLines,
                },
                'save',
            )
            if (saved) setBuilderOpen(false)
        },
        toggleEnabled,
        savePending,
        trigger,
        goBack: () => navigate('/jobs'),
    }
}
