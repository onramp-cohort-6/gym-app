import { useEffect, useState } from 'react'
import Button from '@/kit/ui/Button'
import { FormItem, Form } from '@/kit/ui/Form'
import OtpInput from '@/kit/shared/OtpInput'
import {
    apiResendEmailVerification,
    apiVerifyEmailCode,
} from '@/infrastructure/api/accountApi'
import { ApiError } from '@/core'
import { useForm, Controller } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import type { CommonProps } from '@/kit/types/common'

interface VerifyEmailCodeFormProps extends CommonProps {
    setMessage?: (message: string) => void
    /** Called after the code was accepted — the page re-reads the policy and moves on. */
    onVerified: () => void
    onCorrect: () => void
}

type VerifyEmailCodeFormSchema = {
    code: string
}

const OTP_LENGTH = 6
const RESEND_COOLDOWN_SECONDS = 60

const validationSchema = z.object({
    code: z
        .string()
        .regex(/^\d{6}$/, { message: 'Enter the 6-digit code from the email' }),
})

/** Plain-language message for the stable error codes this screen can see. */
function verificationErrorMessage(error: unknown): string {
    if (error instanceof ApiError) {
        switch (error.code) {
            case 'Auth.InvalidVerificationCode':
                return 'That code is invalid or has expired. Request a new one.'
            case 'Email.ResendTooSoon':
                return 'A code was just sent. Wait a minute before asking for another.'
            case 'Email.TooManyCodes':
                return 'Too many codes were requested. Try again in an hour.'
            case 'Email.SendFailed':
                return 'We could not send the email right now. Try again later.'
            case 'Feature.Disabled':
                return 'Email verification is not available right now.'
            default:
                return error.message || 'Something went wrong. Try again.'
        }
    }
    return 'Something went wrong. Try again.'
}

const VerifyEmailCodeForm = (props: VerifyEmailCodeFormProps) => {
    const { className, setMessage, onVerified, onCorrect } = props
    const [isSubmitting, setSubmitting] = useState(false)
    const [isResending, setResending] = useState(false)
    const [cooldown, setCooldown] = useState(0)
    const [resentNote, setResentNote] = useState(false)

    const {
        handleSubmit,
        formState: { errors },
        control,
        reset,
    } = useForm<VerifyEmailCodeFormSchema>({
        resolver: zodResolver(validationSchema),
        defaultValues: { code: '' },
    })

    useEffect(() => {
        if (cooldown <= 0) return
        const timer = window.setTimeout(() => setCooldown((s) => s - 1), 1000)
        return () => window.clearTimeout(timer)
    }, [cooldown])

    const onSubmit = async (values: VerifyEmailCodeFormSchema) => {
        setSubmitting(true)
        setMessage?.('')
        try {
            await apiVerifyEmailCode(values.code)
            onVerified()
        } catch (error) {
            setMessage?.(verificationErrorMessage(error))
            reset({ code: '' })
        } finally {
            setSubmitting(false)
        }
    }

    const onResend = async () => {
        setResending(true)
        setMessage?.('')
        try {
            await apiResendEmailVerification()
            setResentNote(true)
            setCooldown(RESEND_COOLDOWN_SECONDS)
        } catch (error) {
            setResentNote(false)
            setMessage?.(verificationErrorMessage(error))
            if (
                error instanceof ApiError &&
                error.code === 'Email.ResendTooSoon'
            ) {
                setCooldown(RESEND_COOLDOWN_SECONDS)
            }
        } finally {
            setResending(false)
        }
    }

    return (
        <div className={className}>
            <Form onSubmit={handleSubmit(onSubmit)}>
                <FormItem
                    invalid={Boolean(errors.code)}
                    errorMessage={errors.code?.message}
                >
                    <Controller
                        name="code"
                        control={control}
                        render={({ field }) => (
                            <OtpInput
                                autoFocus
                                length={OTP_LENGTH}
                                invalid={Boolean(errors.code)}
                                value={field.value}
                                onChange={field.onChange}
                            />
                        )}
                    />
                </FormItem>
                <Button
                    block
                    loading={isSubmitting}
                    variant="solid"
                    type="submit"
                >
                    {isSubmitting ? 'Verifying...' : 'Verify email'}
                </Button>
            </Form>
            <div className="mt-4 flex items-center justify-between text-sm">
                <Button
                    size="sm"
                    variant="plain"
                    type="button"
                    loading={isResending}
                    disabled={cooldown > 0}
                    onClick={onResend}
                >
                    {cooldown > 0
                        ? `Resend code (${cooldown}s)`
                        : 'Resend code'}
                </Button>
                <Button
                    size="sm"
                    variant="plain"
                    type="button"
                    onClick={onCorrect}
                >
                    Wrong email?
                </Button>
            </div>
            {resentNote && (
                <p className="mt-2 text-center text-sm">A new code was sent.</p>
            )}
        </div>
    )
}

export default VerifyEmailCodeForm
