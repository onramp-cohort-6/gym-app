import { useEffect, useMemo, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useVirtualizer } from '@tanstack/react-virtual'
import { Notification, toast } from '@/kit/ui'
import {
    apiExportJobRunLogs,
    JobLogLevel,
    JobRunStatus,
} from '@/infrastructure/api/jobApi'
import type { JobRunLog } from '@/infrastructure/api/jobApi'
import {
    formatJobRunLogExport,
    jobApiErrorMessage,
} from '@/features/jobs/hooks/jobPresentation'
import type {
    HighlightPart,
    JobRunLogViewerSectionProps,
    LogLevelOption,
} from '@/features/jobs/JobRunDetail/sections/JobRunLogViewerSection/interfaces'

function highlight(text: string, query: string): HighlightPart[] {
    if (!query) return [{ text, match: false }]
    const escaped = query.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')
    const regex = new RegExp(escaped, 'ig')
    const parts: HighlightPart[] = []
    let last = 0
    let match = regex.exec(text)
    while (match) {
        if (match.index > last) {
            parts.push({ text: text.slice(last, match.index), match: false })
        }
        parts.push({ text: match[0], match: true })
        last = match.index + match[0].length
        match = regex.exec(text)
    }
    if (last < text.length) {
        parts.push({ text: text.slice(last), match: false })
    }
    return parts.length ? parts : [{ text, match: false }]
}

function logMatches(log: JobRunLog, query: string): boolean {
    if (!query) return false
    const q = query.toLowerCase()
    return (
        log.message.toLowerCase().includes(q) ||
        (log.source ?? '').toLowerCase().includes(q) ||
        (log.exception ?? '').toLowerCase().includes(q)
    )
}

export default function useJobRunLogViewerSection(
    props: JobRunLogViewerSectionProps,
) {
    const { t } = useTranslation()
    const parentRef = useRef<HTMLDivElement>(null)
    const [minLevel, setMinLevel] = useState<JobLogLevel | undefined>()
    const [query, setQuery] = useState('')
    const [follow, setFollow] = useState(true)
    const [matchCursor, setMatchCursor] = useState(0)
    const [expanded, setExpanded] = useState<Record<number, boolean>>({})
    const [exporting, setExporting] = useState(false)

    const visibleLogs = useMemo(
        () =>
            minLevel
                ? props.logs.filter((log) => log.level >= minLevel)
                : props.logs,
        [props.logs, minLevel],
    )

    const matchIndexes = useMemo(() => {
        if (!query.trim()) return []
        return visibleLogs.reduce<number[]>((acc, log, index) => {
            if (logMatches(log, query.trim())) acc.push(index)
            return acc
        }, [])
    }, [visibleLogs, query])

    const virtualizer = useVirtualizer({
        count: visibleLogs.length,
        getScrollElement: () => parentRef.current,
        estimateSize: () => 28,
        overscan: 24,
    })

    useEffect(() => {
        if (props.status === JobRunStatus.Scheduled || props.live) {
            setFollow(true)
        }
    }, [props.runId, props.live, props.status])

    useEffect(() => {
        if (!follow || !visibleLogs.length) return
        virtualizer.scrollToIndex(visibleLogs.length - 1, { align: 'end' })
    }, [follow, visibleLogs.length, virtualizer])

    useEffect(() => {
        if (!matchIndexes.length) {
            setMatchCursor(0)
            return
        }
        if (matchCursor >= matchIndexes.length) setMatchCursor(0)
    }, [matchIndexes, matchCursor])

    const goToMatch = (index: number) => {
        const row = matchIndexes[index]
        if (row === undefined) return
        setMatchCursor(index)
        setFollow(false)
        virtualizer.scrollToIndex(row, { align: 'center' })
    }

    const copyAll = async () => {
        const lines = query.trim()
            ? visibleLogs.filter((log) => logMatches(log, query.trim()))
            : visibleLogs
        try {
            await navigator.clipboard.writeText(formatJobRunLogExport(lines))
            toast.push(
                <Notification
                    title={t('jobs.logs.copied', { count: lines.length })}
                    type="success"
                />,
                { placement: 'top-center' },
            )
        } catch (err) {
            toast.push(
                <Notification title={t('jobs.logs.copyFailed')} type="danger">
                    {jobApiErrorMessage(err, t('jobs.logs.copyFailed'))}
                </Notification>,
                { placement: 'top-center' },
            )
        }
    }

    const download = async () => {
        setExporting(true)
        try {
            await apiExportJobRunLogs(props.runId, minLevel)
        } catch (err) {
            toast.push(
                <Notification
                    title={t('jobs.logs.downloadFailed')}
                    type="danger"
                >
                    {jobApiErrorMessage(err, t('jobs.logs.downloadFailed'))}
                </Notification>,
                { placement: 'top-center' },
            )
        } finally {
            setExporting(false)
        }
    }

    const levelOptions: LogLevelOption[] = [
        { value: '', label: t('jobs.logs.allLevels') },
        { value: String(JobLogLevel.Debug), label: t('jobs.logs.debug') },
        {
            value: String(JobLogLevel.Information),
            label: t('jobs.logs.information'),
        },
        { value: String(JobLogLevel.Warning), label: t('jobs.logs.warning') },
        { value: String(JobLogLevel.Error), label: t('jobs.logs.error') },
    ]

    return {
        parentRef,
        virtualizer,
        visibleLogs,
        minLevel,
        query,
        follow,
        matchIndexes,
        matchCursor,
        expanded,
        exporting,
        levelOptions,
        empty:
            visibleLogs.length === 0 &&
            (props.status === JobRunStatus.Scheduled ||
                props.logs.length === 0),
        highlight: (text: string) => highlight(text, query.trim()),
        setQuery,
        setFollow,
        setMinLevel: (value: JobLogLevel | undefined) => setMinLevel(value),
        toggleExpand: (sequence: number) =>
            setExpanded((prev) => ({ ...prev, [sequence]: !prev[sequence] })),
        nextMatch: () => {
            if (!matchIndexes.length) return
            goToMatch((matchCursor + 1) % matchIndexes.length)
        },
        prevMatch: () => {
            if (!matchIndexes.length) return
            goToMatch(
                (matchCursor - 1 + matchIndexes.length) % matchIndexes.length,
            )
        },
        onScroll: () => {
            const el = parentRef.current
            if (!el) return
            const atBottom =
                el.scrollHeight - el.scrollTop - el.clientHeight < 48
            if (!atBottom && follow) setFollow(false)
        },
        copyAll,
        download,
    }
}
