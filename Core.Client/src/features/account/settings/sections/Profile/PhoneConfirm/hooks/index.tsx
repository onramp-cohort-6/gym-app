import { useEffect, useState } from 'react'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import {
    apiConfirmPhoneNumber,
    apiSendPhoneCode,
} from '@/infrastructure/api/phoneNumberApi'
import type { PhoneConfirmProps, PhoneConfirmState } from '../interfaces'

/** Mirrors the backend's default SMS cooldown, so the button is not offered before it would be accepted. */
const RESEND_COOLDOWN_SECONDS = 60

/**
 * State and actions behind confirming one phone number with an SMS code. Only mounted while the SMS
 * capability is on (the parent decides), so no request is ever made for an inactive service.
 */
export default function usePhoneConfirm({
    phoneNumberId,
    onConfirmed,
}: PhoneConfirmProps): PhoneConfirmState {
    const [step, setStep] = useState<PhoneConfirmState['step']>('idle')
    const [code, setCode] = useState('')
    const [isSending, setIsSending] = useState(false)
    const [isConfirming, setIsConfirming] = useState(false)
    const [cooldownSeconds, setCooldownSeconds] = useState(0)

    useEffect(() => {
        if (cooldownSeconds <= 0) return
        const timer = window.setTimeout(
            () => setCooldownSeconds((s) => s - 1),
            1000,
        )
        return () => window.clearTimeout(timer)
    }, [cooldownSeconds])

    const onCodeChange = (value: string) =>
        setCode(value.replace(/\D/g, '').slice(0, 6))

    const onSendCode = async () => {
        setIsSending(true)
        try {
            await apiSendPhoneCode(phoneNumberId)
            setStep('codeSent')
            setCode('')
            setCooldownSeconds(RESEND_COOLDOWN_SECONDS)
            toast.push(
                <Notification
                    title="We texted you a code"
                    type="success"
                    duration={3000}
                />,
                { placement: 'top-center' },
            )
        } catch (error) {
            showApiErrorToast(error, 'Unable to send the code')
        } finally {
            setIsSending(false)
        }
    }

    const onConfirm = async () => {
        if (code.length !== 6) return
        setIsConfirming(true)
        try {
            await apiConfirmPhoneNumber(phoneNumberId, code)
            toast.push(
                <Notification title="Phone number confirmed" type="success" />,
                { placement: 'top-center' },
            )
            onConfirmed()
        } catch (error) {
            setCode('')
            showApiErrorToast(error, 'Unable to confirm the number')
        } finally {
            setIsConfirming(false)
        }
    }

    return {
        step,
        code,
        onCodeChange,
        isSending,
        isConfirming,
        cooldownSeconds,
        onSendCode,
        onConfirm,
    }
}
