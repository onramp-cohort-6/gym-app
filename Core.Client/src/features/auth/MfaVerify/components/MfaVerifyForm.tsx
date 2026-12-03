import { useEffect, useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import { FormItem, Form } from '@/kit/ui/Form'
import OtpInput from '@/kit/shared/OtpInput'
import { useAuth } from '@/auth'
import { apiSendMfaCode, apiVerifyMfa } from '@/infrastructure/api/mfaApi'
import { TooManyRequestsError } from '@/core'
import {
    MFA_CHANNEL_OPTIONS,
    MFA_CHANNEL_TOTP,
    mfaChannelLabel,
} from '@/domain/constants/mfaChannel.constant'
import { useForm, Controller } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import type { MfaChannelValue } from '@/domain/constants/mfaChannel.constant'
import type { CommonProps } from '@/kit/types/common'

interface MfaVerifyFormProps extends CommonProps {
    challengeToken: string
    availableChannels: number[]
    preferredChannel: number
    email?: string
    setMessage?: (message: string) => void
}

type MfaVerifyFormSchema = {
    code: string
}

const OTP_LENGTH = 6
const RESEND_COOLDOWN_SECONDS = 30
/** Recovery codes are 10 hex characters; anything shorter cannot be one. */
const RECOVERY_CODE_MIN_LENGTH = 8

const validationSchema = z.object({
    code: z.string().min(OTP_LENGTH, { message: 'Please enter a valid code' }),
})

const MfaVerifyForm = (props: MfaVerifyFormProps) => {
    const {
        className,
        challengeToken,
        availableChannels,
        preferredChannel,
        email,
        setMessage,
    } = props

    const { t } = useTranslation()
    const { completeMfaSignIn } = useAuth()

    const channelOptions = MFA_CHANNEL_OPTIONS.filter((o) =>
        availableChannels.includes(o.value),
    )

    const [selectedChannel, setSelectedChannel] = useState<MfaChannelValue>(
        (channelOptions.some((o) => o.value === preferredChannel)
            ? preferredChannel
            : channelOptions[0]?.value) as MfaChannelValue,
    )
    const [isSubmitting, setSubmitting] = useState(false)
    const [isSending, setSending] = useState(false)
    const [cooldown, setCooldown] = useState(0)
    const [useRecovery, setUseRecovery] = useState(false)
    const [recoveryCode, setRecoveryCode] = useState('')

    useEffect(() => {
        if (cooldown <= 0) return
        const timer = setInterval(() => setCooldown((c) => c - 1), 1000)
        return () => clearInterval(timer)
    }, [cooldown])

    const {
        handleSubmit,
        formState: { errors },
        control,
    } = useForm<MfaVerifyFormSchema>({
        resolver: zodResolver(validationSchema),
    })

    const needsSendStep = selectedChannel !== MFA_CHANNEL_TOTP

    const errorText = (error: unknown, fallback: string) =>
        error instanceof TooManyRequestsError
            ? t('policy.mfaVerify.tooManyAttempts')
            : error instanceof Error
              ? error.message
              : fallback

    const handleSendCode = async (
        channel: MfaChannelValue = selectedChannel,
    ) => {
        setSending(true)
        try {
            await apiSendMfaCode({ challengeToken, channel })
            setCooldown(RESEND_COOLDOWN_SECONDS)
            setMessage?.('')
        } catch (error) {
            setMessage?.(errorText(error, t('policy.mfaVerify.sendFailed')))
        } finally {
            setSending(false)
        }
    }

    // Auto-send (Plan decision #2): when the account's one and only way in is a delivered code,
    // send it the moment the challenge screen opens. With several methods the user picks, so a
    // text message is never paid for when they prefer their authenticator app. The ref keeps
    // React's double effect run in development from sending two codes.
    const autoSent = useRef(false)
    useEffect(() => {
        if (autoSent.current) return
        if (
            channelOptions.length === 1 &&
            channelOptions[0].value !== MFA_CHANNEL_TOTP
        ) {
            autoSent.current = true
            void handleSendCode(channelOptions[0].value)
        }
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [])

    const handleChannelChange = (channel: MfaChannelValue) => {
        setSelectedChannel(channel)
        setCooldown(0)
        setUseRecovery(false)
    }

    const finishSignIn = async (code: string, channel: MfaChannelValue) => {
        setSubmitting(true)
        try {
            const resp = await apiVerifyMfa({
                challengeToken,
                code,
                channel,
            })
            if (resp.data?.accessToken) {
                completeMfaSignIn(resp.data.accessToken, email)
                return
            }
            setMessage?.(t('policy.mfaVerify.verifyFailed'))
        } catch (error) {
            setMessage?.(errorText(error, t('policy.mfaVerify.verifyFailed')))
        } finally {
            setSubmitting(false)
        }
    }

    const onVerify = (values: MfaVerifyFormSchema) =>
        finishSignIn(values.code, selectedChannel)

    // Recovery codes always go through the Totp entry: it needs no delivery service, so it still
    // works when the email/SMS channel the user would otherwise pick is the thing that is broken.
    const onVerifyRecovery = (event: FormEvent) => {
        event.preventDefault()
        const code = recoveryCode.trim()
        if (code.length < RECOVERY_CODE_MIN_LENGTH) return
        void finishSignIn(code, MFA_CHANNEL_TOTP)
    }

    return (
        <div className={className}>
            {!useRecovery && channelOptions.length > 1 && (
                <div className="mb-6">
                    <p className="text-sm font-semibold mb-2">
                        {t('policy.mfaVerify.verifyUsing')}
                    </p>
                    <div className="flex flex-wrap gap-2">
                        {channelOptions.map((option) => (
                            <Button
                                key={option.value}
                                type="button"
                                size="sm"
                                variant={
                                    selectedChannel === option.value
                                        ? 'solid'
                                        : 'default'
                                }
                                onClick={() =>
                                    handleChannelChange(option.value)
                                }
                            >
                                {mfaChannelLabel(option.value)}
                            </Button>
                        ))}
                    </div>
                </div>
            )}

            {useRecovery ? (
                <form onSubmit={onVerifyRecovery}>
                    <FormItem label={t('policy.mfaVerify.recoveryLabel')}>
                        <Input
                            autoFocus
                            autoComplete="off"
                            value={recoveryCode}
                            placeholder={t(
                                'policy.mfaVerify.recoveryPlaceholder',
                            )}
                            onChange={(e) => setRecoveryCode(e.target.value)}
                        />
                    </FormItem>
                    <p className="text-xs text-gray-400 mb-4">
                        {t('policy.mfaVerify.recoveryHint')}
                    </p>
                    <Button
                        block
                        loading={isSubmitting}
                        disabled={
                            recoveryCode.trim().length <
                            RECOVERY_CODE_MIN_LENGTH
                        }
                        variant="solid"
                        type="submit"
                    >
                        {isSubmitting
                            ? t('policy.mfaVerify.verifying')
                            : t('policy.mfaVerify.verify')}
                    </Button>
                </form>
            ) : (
                <>
                    {needsSendStep && (
                        <div className="mb-4">
                            <Button
                                block
                                type="button"
                                variant="default"
                                loading={isSending}
                                disabled={cooldown > 0}
                                onClick={() => handleSendCode()}
                            >
                                {cooldown > 0
                                    ? t('policy.mfaVerify.resendIn', {
                                          seconds: cooldown,
                                      })
                                    : t('policy.mfaVerify.sendVia', {
                                          channel:
                                              mfaChannelLabel(selectedChannel),
                                      })}
                            </Button>
                        </div>
                    )}

                    <Form onSubmit={handleSubmit(onVerify)}>
                        <FormItem
                            label={t('policy.mfaVerify.codeLabel')}
                            invalid={Boolean(errors.code)}
                            errorMessage={errors.code?.message}
                        >
                            <Controller
                                name="code"
                                control={control}
                                render={({ field }) => (
                                    <OtpInput
                                        placeholder=""
                                        inputClass="h-[58px]"
                                        length={OTP_LENGTH}
                                        {...field}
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
                            {isSubmitting
                                ? t('policy.mfaVerify.verifying')
                                : t('policy.mfaVerify.verify')}
                        </Button>
                    </Form>
                </>
            )}

            <div className="mt-4 text-center">
                <Button
                    type="button"
                    size="sm"
                    variant="plain"
                    onClick={() => setUseRecovery((value) => !value)}
                >
                    {useRecovery
                        ? t('policy.mfaVerify.useCode')
                        : t('policy.mfaVerify.useRecovery')}
                </Button>
            </div>
        </div>
    )
}

export default MfaVerifyForm
