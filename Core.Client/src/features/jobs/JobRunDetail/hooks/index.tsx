import { useEffect, useState } from 'react'
import { useNavigate, useParams } from 'react-router'
import { useTranslation } from 'react-i18next'
import { Notification, toast } from '@/kit/ui'
import { useJobRunStream } from '@/hooks/useJobRunStream'
import { JobRunStatus } from '@/infrastructure/api/jobApi'
import { parseApiDate } from '@/utils/parseApiDate'
import { formatDurationMs } from '@/features/jobs/hooks/jobPresentation'
import type { JobRunDetailProps } from '@/features/jobs/JobRunDetail/interfaces'

export default function useJobRunDetailPage(props: JobRunDetailProps) {
    const { t } = useTranslation()
    const navigate = useNavigate()
    const params = useParams<{ key: string; runId: string }>()
    const runId = props.runId ?? params.runId
    const stream = useJobRunStream(runId)
    const [nowMs, setNowMs] = useState(() => Date.now())

    useEffect(() => {
        if (stream.run?.status !== JobRunStatus.Running) return
        const timer = window.setInterval(() => setNowMs(Date.now()), 1000)
        return () => window.clearInterval(timer)
    }, [stream.run?.status])

    const start = parseApiDate(stream.run?.startedAt)
    const end = parseApiDate(stream.run?.completedAt)
    const running = stream.run?.status === JobRunStatus.Running
    const elapsedMs = start ? (end?.getTime() ?? nowMs) - start.getTime() : null
    const durationLabel = stream.run
        ? formatDurationMs(
              running ? elapsedMs : (stream.run.durationMs ?? elapsedMs),
              running,
          )
        : '—'

    const copyId = async () => {
        if (!runId) return
        try {
            await navigator.clipboard.writeText(runId)
            toast.push(
                <Notification title={t('jobs.run.copiedId')} type="success" />,
                { placement: 'top-center' },
            )
        } catch {
            // ignore
        }
    }

    const jobKey = stream.run?.jobKey ?? params.key
    return {
        ...stream,
        runId,
        embedded: Boolean(props.embedded),
        durationLabel,
        copyId,
        goBack: () => {
            if (jobKey) navigate(`/jobs/${encodeURIComponent(jobKey)}`)
            else navigate('/jobs')
        },
    }
}
