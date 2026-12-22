import { createElement, useCallback, useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { NotImplementedError } from '@/core'
import { Notification, toast } from '@/kit/ui'
import {
    apiGetCheckInQr,
    apiGetJoinCode,
    apiRegenerateJoinCode,
    apiRotateCheckInQr,
} from '@/infrastructure/api/gym/checkInApi'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import type {
    CheckInQrDto,
    JoinCodeDto,
} from '@/infrastructure/api/gym/checkInApi'
import type { CheckInSetupState, Loaded, PendingAction } from '../interfaces'

const LOADING = { status: 'loading', data: null } as const

const showSuccess = (title: string) =>
    toast.push(createElement(Notification, { title, type: 'success' }), {
        placement: 'top-center',
    })

const failed = <T>(error: unknown): Loaded<T> => ({
    status: error instanceof NotImplementedError ? 'unavailable' : 'error',
    data: null,
})

export default function useCheckInSetup(): CheckInSetupState {
    const { t } = useTranslation()
    const [qr, setQr] = useState<Loaded<CheckInQrDto>>(LOADING)
    const [joinCode, setJoinCode] = useState<Loaded<JoinCodeDto>>(LOADING)
    const [pending, setPending] = useState<PendingAction | null>(null)
    // Kept apart from `pending` so the dialog keeps its wording while it closes.
    const [isConfirmOpen, setIsConfirmOpen] = useState(false)
    const [isSaving, setIsSaving] = useState(false)
    const [version, setVersion] = useState(0)
    const inFlight = useRef(false)

    useEffect(() => {
        let cancelled = false
        setQr(LOADING)
        setJoinCode(LOADING)
        apiGetCheckInQr()
            .then((data) => !cancelled && setQr({ status: 'ready', data }))
            .catch((error) => !cancelled && setQr(failed(error)))
        apiGetJoinCode()
            .then(
                (data) => !cancelled && setJoinCode({ status: 'ready', data }),
            )
            .catch((error) => !cancelled && setJoinCode(failed(error)))
        return () => {
            cancelled = true
        }
    }, [version])

    const reload = useCallback(() => setVersion((v) => v + 1), [])

    const cancel = useCallback(() => {
        if (!inFlight.current) setIsConfirmOpen(false)
    }, [])

    const confirm = useCallback(async () => {
        if (!pending || inFlight.current) return
        inFlight.current = true
        setIsSaving(true)
        const rotating = pending === 'rotateQr'
        try {
            if (rotating) {
                const data = await apiRotateCheckInQr()
                setQr({ status: 'ready', data })
                showSuccess(t('gym.checkIn.qrRotated'))
            } else {
                const data = await apiRegenerateJoinCode()
                setJoinCode({ status: 'ready', data })
                showSuccess(t('gym.checkIn.joinCodeChanged'))
            }
            setIsConfirmOpen(false)
        } catch (error) {
            showApiErrorToast(
                error,
                t(
                    rotating
                        ? 'gym.checkIn.rotateFailed'
                        : 'gym.checkIn.joinCodeFailed',
                ),
            )
        } finally {
            inFlight.current = false
            setIsSaving(false)
        }
    }, [pending, t])

    const ask = useCallback((action: PendingAction) => {
        setPending(action)
        setIsConfirmOpen(true)
    }, [])

    const print = useCallback(() => window.print(), [])

    return {
        qr,
        joinCode,
        pending,
        isSaving,
        reload,
        isConfirmOpen,
        ask,
        cancel,
        confirm,
        print,
    }
}
