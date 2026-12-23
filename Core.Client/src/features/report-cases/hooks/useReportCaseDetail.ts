import { createElement, useCallback, useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { ApiError } from '@/core'
import {
    apiActOnReportCase,
    apiGetReportCase,
} from '@/infrastructure/api/gym/reportApi'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import type {
    ModerationActionType,
    ReportCaseActionResultDto,
    ReportCaseDto,
} from '@/infrastructure/api/gym/reportApi'
import type { ReportCaseDetailState } from '../interfaces'

/** These reach the member or cannot be taken back, so they are asked about first. */
const NEEDS_CONFIRMATION: ModerationActionType[] = [
    'RemoveContent',
    'WarnMember',
]

/** What an action does to the content; the reply carries only the case status and the log line. */
const CONTENT_AFTER: Partial<
    Record<ModerationActionType, ReportCaseDto['content']['contentStatus']>
> = {
    HideContent: 'Hidden',
    RemoveContent: 'Deleted',
    RestoreContent: 'Visible',
}

const applyResult = (
    current: ReportCaseDto,
    result: ReportCaseActionResultDto,
): ReportCaseDto => ({
    ...current,
    status: result.status,
    content: {
        ...current.content,
        contentStatus:
            CONTENT_AFTER[result.action.action] ??
            current.content.contentStatus,
    },
    actions: [...current.actions, result.action],
})

const pushToast = (title: string, type: 'success' | 'danger') =>
    toast.push(createElement(Notification, { title, type }), {
        placement: 'top-center',
    })

export default function useReportCaseDetail(
    caseId: string | undefined,
    close: () => void,
    reloadList: () => void,
): ReportCaseDetailState {
    const { t } = useTranslation()
    const [loaded, setLoaded] = useState<ReportCaseDto | null>(null)
    const [failedId, setFailedId] = useState<string | null>(null)
    const [attempt, setAttempt] = useState(0)
    const [note, setNote] = useState('')
    const [runningAction, setRunningAction] =
        useState<ModerationActionType | null>(null)
    const [confirming, setConfirming] = useState<ModerationActionType | null>(
        null,
    )
    // State alone updates too late to stop a fast double click.
    const running = useRef(false)
    // The case on screen now, so a late answer does not act on the drawer of another one.
    const openId = useRef(caseId)
    openId.current = caseId

    const caseGone = useCallback(
        (id: string) => {
            pushToast(t('reportCases.errors.notFound'), 'danger')
            if (openId.current === id) close()
            reloadList()
        },
        [t, close, reloadList],
    )
    // Kept in a ref so a new language or a new list does not load the case again.
    const caseGoneRef = useRef(caseGone)
    caseGoneRef.current = caseGone

    useEffect(() => {
        setNote('')
        setConfirming(null)
    }, [caseId])

    useEffect(() => {
        setLoaded(null)
        setFailedId(null)
        if (!caseId) return
        let active = true
        apiGetReportCase(caseId)
            .then((reportCase) => {
                if (active) setLoaded(reportCase)
            })
            .catch((error: unknown) => {
                if (!active) return
                if (
                    error instanceof ApiError &&
                    error.code === 'ReportCase.NotFound'
                ) {
                    caseGoneRef.current(caseId)
                } else {
                    setFailedId(caseId)
                }
            })
        return () => {
            active = false
        }
    }, [caseId, attempt])

    const run = useCallback(
        async (action: ModerationActionType) => {
            const id = openId.current
            if (!id || running.current) return
            running.current = true
            setRunningAction(action)
            try {
                const result = await apiActOnReportCase(id, {
                    action,
                    note: note.trim() || null,
                })
                setLoaded((current) =>
                    current?.id === id ? applyResult(current, result) : current,
                )
                if (openId.current === id) setNote('')
                pushToast(t(`reportCases.done.${action}`), 'success')
                reloadList()
            } catch (error) {
                const code = error instanceof ApiError ? error.code : null
                if (code === 'ReportCase.NotFound') {
                    caseGone(id)
                } else if (code === 'ReportCase.ActionNotApplicable') {
                    // Someone else probably acted first, so show the case as it is now.
                    pushToast(t('reportCases.errors.notApplicable'), 'danger')
                    setAttempt((n) => n + 1)
                    reloadList()
                } else {
                    showApiErrorToast(error, t('reportCases.errors.action'))
                }
            } finally {
                running.current = false
                setRunningAction(null)
                setConfirming(null)
            }
        },
        [note, t, caseGone, reloadList],
    )

    const reportCase = loaded && loaded.id === caseId ? loaded : null
    const hasFailed = Boolean(caseId) && failedId === caseId

    return {
        reportCase,
        isLoading: Boolean(caseId) && !reportCase && !hasFailed,
        hasFailed,
        retry: () => setAttempt((n) => n + 1),
        note,
        setNote,
        runningAction,
        confirming,
        choose: (action) => {
            if (NEEDS_CONFIRMATION.includes(action)) setConfirming(action)
            else void run(action)
        },
        confirm: () => {
            if (confirming) void run(confirming)
        },
        cancelConfirm: () => setConfirming(null),
    }
}
