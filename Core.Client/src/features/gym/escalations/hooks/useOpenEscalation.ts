import { createElement, useCallback, useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { ApiError, NotImplementedError } from '@/core'
import {
    apiAnswerEscalation,
    apiCloseEscalation,
    apiGetEscalation,
} from '@/infrastructure/api/gym/assistantEscalationApi'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import type {
    EscalationDto,
    EscalationRowDto,
} from '@/infrastructure/api/gym/assistantEscalationApi'
import type { OpenEscalationState } from '../interfaces'

const NOT_FOUND = 'Escalation.NotFound'
const NOT_OPEN = 'Escalation.NotOpen'

const pushToast = (title: string, type: 'success' | 'warning') =>
    toast.push(createElement(Notification, { title, type }), {
        placement: 'top-center',
    })

const errorCode = (error: unknown) =>
    error instanceof ApiError ? error.code : null

/**
 * Reads the escalation each time the drawer opens on a row, and answers or closes it. The reply box starts
 * with the assistant's draft, which is only ever sent by `answer`.
 */
export default function useOpenEscalation(
    row: EscalationRowDto | null,
    closeDrawer: () => void,
    reload: () => void,
): OpenEscalationState {
    const { t } = useTranslation()
    const [escalation, setEscalation] = useState<EscalationDto | null>(null)
    // A locale key, not the text: translating here would re-read the escalation on a language change.
    const [loadErrorKey, setLoadErrorKey] = useState<string | null>(null)
    const [attempt, setAttempt] = useState(0)
    const [reply, setReply] = useState('')
    const [reason, setReason] = useState('')
    const [isConfirmingClose, setConfirmingClose] = useState(false)
    const [pending, setPending] = useState<OpenEscalationState['pending']>(null)
    // State updates too late to stop a fast second click.
    const busy = useRef(false)

    useEffect(() => {
        setEscalation(null)
        setLoadErrorKey(null)
        setReply('')
        setReason('')
        setConfirmingClose(false)
        if (!row) return
        let isCurrent = true
        apiGetEscalation(row.id)
            .then((loaded) => {
                if (!isCurrent) return
                setEscalation(loaded)
                setReply(loaded.draftReply ?? '')
            })
            .catch((error: unknown) => {
                if (!isCurrent) return
                if (error instanceof NotImplementedError) {
                    setLoadErrorKey('gym.escalations.unavailable')
                } else if (errorCode(error) === NOT_FOUND) {
                    setLoadErrorKey('gym.escalations.notFound')
                } else {
                    setLoadErrorKey('gym.escalations.openFailed')
                }
            })
        return () => {
            isCurrent = false
        }
    }, [row, attempt])

    const retry = useCallback(() => setAttempt((value) => value + 1), [])

    const act = useCallback(
        async (
            kind: 'answer' | 'close',
            request: () => Promise<unknown>,
            done: string,
            failed: string,
        ) => {
            if (busy.current) return
            busy.current = true
            setPending(kind)
            try {
                await request()
                pushToast(done, 'success')
                closeDrawer()
                reload()
            } catch (error) {
                if (errorCode(error) === NOT_OPEN) {
                    // Someone else got there first: read it again, which shows it read only.
                    pushToast(t('gym.escalations.notOpen'), 'warning')
                    retry()
                    reload()
                } else if (errorCode(error) === NOT_FOUND) {
                    pushToast(t('gym.escalations.notFound'), 'warning')
                    closeDrawer()
                    reload()
                } else {
                    showApiErrorToast(error, failed)
                }
            } finally {
                busy.current = false
                setPending(null)
            }
        },
        [closeDrawer, reload, retry, t],
    )

    const answer = useCallback(async () => {
        const content = reply.trim()
        if (!escalation || !content) return
        await act(
            'answer',
            () => apiAnswerEscalation(escalation.id, content),
            t('gym.escalations.answered'),
            t('gym.escalations.answerFailed'),
        )
    }, [act, escalation, reply, t])

    const close = useCallback(async () => {
        if (!escalation) return
        await act(
            'close',
            () =>
                apiCloseEscalation(escalation.id, {
                    reason: reason.trim() || null,
                }),
            t('gym.escalations.closed'),
            t('gym.escalations.closeFailed'),
        )
    }, [act, escalation, reason, t])

    return {
        escalation,
        loadError: loadErrorKey ? t(loadErrorKey) : null,
        retry,
        reply,
        setReply,
        reason,
        setReason,
        isConfirmingClose,
        setConfirmingClose,
        pending,
        answer,
        close,
    }
}
