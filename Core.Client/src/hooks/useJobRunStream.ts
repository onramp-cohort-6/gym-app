import { useCallback, useEffect, useRef, useState } from 'react'
import * as signalR from '@microsoft/signalr'
import {
    tokenProvider,
    ForbiddenError,
    NotFoundError,
    UnauthorizedError,
} from '@/core'
import { useSessionUser } from '@/store/authStore'
import { getScopeEpoch, useScopeEpoch } from '@/auth/sessionLifecycle'
import { isLiveScopedConnection } from '@/hooks/scopeGuards'
import endpointConfig from '@/configs/endpoint.config'
import {
    apiGetJobRun,
    apiGetJobRunLogs,
    JobRunStatus,
} from '@/infrastructure/api/jobApi'
import type {
    JobRunDetail,
    JobRunLog,
    JobRunLogsEvent,
    JobRunProgressEvent,
    JobRunStatusEvent,
} from '@/infrastructure/api/jobApi'
import {
    isJobRunLive,
    isJobsForbidden,
    isJobsNotFound,
    jobApiErrorMessage,
} from '@/features/jobs/hooks/jobPresentation'

const LOG_PAGE_SIZE = 2000

export interface JobRunStreamState {
    run: JobRunDetail | null
    logs: JobRunLog[]
    loading: boolean
    error: string
    forbidden: boolean
    notFound: boolean
    live: boolean
}

function jobsHubUrl(): string {
    // Same convention as useNotificationHub: base (/api/v1) + hub path.
    const baseUrl = import.meta.env.VITE_API_BASE_URL ?? '/api'
    return `${baseUrl}${endpointConfig.jobsHub}`
}

export function createJobsHubConnection(): signalR.HubConnection {
    return new signalR.HubConnectionBuilder()
        .withUrl(jobsHubUrl(), {
            accessTokenFactory: () => tokenProvider.getToken() ?? '',
            skipNegotiation: false,
        })
        .withAutomaticReconnect()
        .configureLogging(signalR.LogLevel.Warning)
        .build()
}

function mergeLogs(current: JobRunLog[], incoming: JobRunLog[]): JobRunLog[] {
    if (!incoming.length) return current
    const map = new Map<number, JobRunLog>()
    for (const item of current) map.set(item.sequence, item)
    for (const item of incoming) map.set(item.sequence, item)
    return [...map.values()].sort((a, b) => a.sequence - b.sequence)
}

function lastSequenceOf(logs: JobRunLog[]): number {
    if (!logs.length) return 0
    return logs[logs.length - 1].sequence
}

async function fetchLogPages(
    runId: string,
    afterSequence: number,
): Promise<{ items: JobRunLog[]; runStatus: JobRunStatus | null }> {
    const items: JobRunLog[] = []
    let cursor = afterSequence
    let runStatus: JobRunStatus | null = null
    for (;;) {
        const result = await apiGetJobRunLogs(runId, {
            afterSequence: cursor,
            take: LOG_PAGE_SIZE,
        })
        const page = result.data
        if (!page) break
        items.push(...page.items)
        runStatus = page.runStatus
        if (!page.hasMore || page.items.length === 0) break
        cursor = page.lastSequence
    }
    return { items, runStatus }
}

function patchRunFromStatus(
    run: JobRunDetail | null,
    event: JobRunStatusEvent,
): JobRunDetail | null {
    if (!run || run.id !== event.runId) {
        if (!run) return run
        return run
    }
    return {
        ...run,
        status: event.status,
        startedAt: event.startedAt ?? run.startedAt,
        completedAt: event.completedAt ?? run.completedAt,
        error: event.error,
    }
}

function patchRunFromProgress(
    run: JobRunDetail | null,
    event: JobRunProgressEvent,
): JobRunDetail | null {
    if (!run || run.id !== event.runId) return run
    return {
        ...run,
        progressPercent: event.progressPercent,
        processedItems: event.processedItems,
        totalItems: event.totalItems,
        progressMessage: event.progressMessage,
    }
}

export function useJobRunStream(runId: string | undefined): JobRunStreamState {
    const signedIn = useSessionUser((s) => s.session.signedIn)
    // Rebuilt at every session boundary — events arriving on the old
    // connection (or REST catch-ups resolving) after a 'workspace-changed'
    // boundary carry the old scope's data and are fenced by the epoch.
    const epoch = useScopeEpoch()
    const [run, setRun] = useState<JobRunDetail | null>(null)
    const [logs, setLogs] = useState<JobRunLog[]>([])
    const [loading, setLoading] = useState(true)
    const [error, setError] = useState('')
    const [forbidden, setForbidden] = useState(false)
    const [notFound, setNotFound] = useState(false)
    const [live, setLive] = useState(false)
    const logsRef = useRef<JobRunLog[]>([])

    const commitLogs = useCallback((incoming: JobRunLog[]) => {
        const next = mergeLogs(logsRef.current, incoming)
        logsRef.current = next
        setLogs(next)
    }, [])

    useEffect(() => {
        logsRef.current = logs
    }, [logs])

    useEffect(() => {
        if (!runId || !signedIn) {
            setRun(null)
            setLogs([])
            logsRef.current = []
            setLive(false)
            setLoading(Boolean(runId))
            return
        }

        let cancelled = false
        let connection: signalR.HubConnection | null = null
        let catchingUp = false
        let pendingLogs: JobRunLog[] = []
        let terminalHandled = false

        // Every state write below is fenced: a 'workspace-changed' boundary
        // between this effect's start and a write drops it (the re-run
        // effect rebuilds under the new epoch), and hub events must come
        // from THIS connection — `connection` goes null in leaveAndStop /
        // cleanup, so events from a torn-down hub are dropped too.
        const stale = () => cancelled || getScopeEpoch() !== epoch
        const liveHub = (hub: signalR.HubConnection) =>
            !stale() && isLiveScopedConnection(connection, hub, epoch)

        const fail = (err: unknown) => {
            if (stale()) return
            setForbidden(isJobsForbidden(err) || err instanceof ForbiddenError)
            setNotFound(isJobsNotFound(err) || err instanceof NotFoundError)
            setError(jobApiErrorMessage(err, 'Unable to load job run.'))
            setLoading(false)
        }

        const applyStatus = (event: JobRunStatusEvent) => {
            if (event.runId !== runId || stale()) return
            setRun((prev) => patchRunFromStatus(prev, event))
        }

        const applyProgress = (event: JobRunProgressEvent) => {
            if (event.runId !== runId || stale()) return
            setRun((prev) => patchRunFromProgress(prev, event))
        }

        const applyLogBatch = (items: JobRunLog[]) => {
            if (stale()) return
            if (catchingUp) {
                pendingLogs = mergeLogs(pendingLogs, items)
                return
            }
            commitLogs(items)
        }

        const catchUpLogs = async () => {
            catchingUp = true
            pendingLogs = []
            const page = await fetchLogPages(
                runId,
                lastSequenceOf(logsRef.current),
            )
            if (stale()) return page.runStatus
            commitLogs(mergeLogs(page.items, pendingLogs))
            catchingUp = false
            pendingLogs = []
            return page.runStatus
        }

        const leaveAndStop = async () => {
            if (!connection) return
            try {
                if (connection.state === signalR.HubConnectionState.Connected) {
                    await connection.invoke('LeaveRun', runId)
                }
            } catch {
                // ignore leave failures during teardown
            }
            try {
                await connection.stop()
            } catch {
                // ignore
            }
            connection = null
            if (!stale()) setLive(false)
        }

        const handleTerminal = async (status: JobRunStatus) => {
            if (
                terminalHandled ||
                (status !== JobRunStatus.Succeeded &&
                    status !== JobRunStatus.Failed)
            ) {
                return
            }
            terminalHandled = true
            try {
                const page = await fetchLogPages(
                    runId,
                    lastSequenceOf(logsRef.current),
                )
                if (!stale()) commitLogs(page.items)
            } catch {
                // keep whatever we already have
            }
            await leaveAndStop()
        }

        const startHub = async () => {
            const hub = createJobsHubConnection()
            connection = hub
            hub.on('job.run.status', (event: JobRunStatusEvent) => {
                if (!liveHub(hub)) return
                applyStatus(event)
                if (
                    event.status === JobRunStatus.Succeeded ||
                    event.status === JobRunStatus.Failed
                ) {
                    void handleTerminal(event.status)
                }
            })
            hub.on('job.run.progress', (event: JobRunProgressEvent) => {
                if (!liveHub(hub)) return
                applyProgress(event)
            })
            hub.on('job.run.logs', (event: JobRunLogsEvent) => {
                if (!liveHub(hub) || event.runId !== runId) return
                applyLogBatch(event.items ?? [])
            })

            const joinAndCatchUp = async () => {
                if (
                    !liveHub(hub) ||
                    hub.state !== signalR.HubConnectionState.Connected
                ) {
                    return
                }
                await hub.invoke('JoinRun', runId)
                await catchUpLogs()
            }

            hub.onreconnected(() => {
                void joinAndCatchUp()
            })

            await hub.start()
            await joinAndCatchUp()
            if (!stale()) setLive(true)
        }

        const load = async () => {
            setLoading(true)
            setError('')
            setForbidden(false)
            setNotFound(false)
            setLogs([])
            logsRef.current = []
            setRun(null)
            try {
                const result = await apiGetJobRun(runId)
                if (stale()) return
                const detail = result.data
                if (!detail) {
                    setNotFound(true)
                    setError('Job run not found.')
                    setLoading(false)
                    return
                }
                setRun(detail)
                if (isJobRunLive(detail.status)) {
                    setLoading(false)
                    await startHub()
                } else {
                    const page = await fetchLogPages(runId, 0)
                    if (stale()) return
                    commitLogs(page.items)
                    setLive(false)
                    setLoading(false)
                }
            } catch (err) {
                if (err instanceof UnauthorizedError) {
                    fail(err)
                    return
                }
                fail(err)
            }
        }

        void load()

        return () => {
            cancelled = true
            if (connection) {
                const current = connection
                connection = null
                current.stop().catch(() => {})
            }
        }
    }, [runId, signedIn, epoch, commitLogs])

    return { run, logs, loading, error, forbidden, notFound, live }
}
