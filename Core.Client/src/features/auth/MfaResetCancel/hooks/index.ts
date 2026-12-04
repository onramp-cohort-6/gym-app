import { useCallback, useEffect, useState } from 'react'
import { useSearchParams } from 'react-router'
import { useTranslation } from 'react-i18next'
import {
    apiCancelMfaReset,
    apiGetMfaResetStatus,
} from '@/infrastructure/api/mfaApi'
import { ApiError, TooManyRequestsError } from '@/core'
import type { MfaResetStatusDto } from '@/infrastructure/api/mfaApi'
import type { MfaResetCancelPhase, MfaResetCancelState } from '../interfaces'

const INVALID_TOKEN_CODE = 'MfaReset.InvalidToken'

/**
 * State of the cancel page opened from the emailed link (`/mfa-reset/cancel?token=...`). Reads the status once with the
 * token (POST, so it never shows up in a URL log) and lets the owner cancel while the reset is still pending. Not gated
 * by the coming-soon flag on purpose: a pending reset can always be stopped.
 */
const useMfaResetCancel = (): MfaResetCancelState => {
    const { t } = useTranslation()
    const [searchParams] = useSearchParams()
    const token = searchParams.get('token')?.trim() ?? ''

    const [phase, setPhase] = useState<MfaResetCancelPhase>(
        token ? 'loading' : 'invalid',
    )
    const [status, setStatus] = useState<MfaResetStatusDto | null>(null)
    const [isCancelling, setCancelling] = useState(false)
    const [message, setMessage] = useState('')

    const load = useCallback(async () => {
        if (!token) return
        try {
            const resp = await apiGetMfaResetStatus(token)
            setStatus(resp.data ?? null)
            setPhase(resp.data ? 'ready' : 'error')
        } catch (error) {
            setPhase(
                error instanceof ApiError && error.code === INVALID_TOKEN_CODE
                    ? 'invalid'
                    : 'error',
            )
        }
    }, [token])

    useEffect(() => {
        void load()
    }, [load])

    const cancelReset = async () => {
        setCancelling(true)
        setMessage('')
        try {
            await apiCancelMfaReset(token)
            await load()
        } catch (error) {
            if (
                error instanceof ApiError &&
                error.code === INVALID_TOKEN_CODE
            ) {
                setPhase('invalid')
            } else if (error instanceof TooManyRequestsError) {
                setMessage(t('policy.mfaReset.tooManyAttempts'))
            } else if (
                error instanceof ApiError &&
                error.code === 'MfaReset.AlreadyCompleted'
            ) {
                setMessage(t('policy.mfaReset.tooLate'))
                await load()
            } else {
                setMessage(t('policy.mfaReset.cancelFailed'))
            }
        } finally {
            setCancelling(false)
        }
    }

    return { phase, status, isCancelling, message, cancelReset }
}

export default useMfaResetCancel
