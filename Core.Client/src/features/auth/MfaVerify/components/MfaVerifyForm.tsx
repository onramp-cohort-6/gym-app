import { useEffect, useState } from 'react'
import Button from '@/kit/ui/Button'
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

    const handleChannelChange = (channel: MfaChannelValue) => {
        setSelectedChannel(channel)
        setCooldown(0)
    }

    const handleSendCode = async () => {
        setSending(true)
        try {
            await apiSendMfaCode({ challengeToken, channel: selectedChannel })
            setCooldown(RESEND_COOLDOWN_SECONDS)
            setMessage?.('')
        } catch (error) {
            setMessage?.(
                error instanceof TooManyRequestsError
                    ? 'Too many attempts — please wait a minute before trying again.'
                    : error instanceof Error
                      ? error.message
                      : 'Unable to send code',
            )
        } finally {
            setSending(false)
        }
    }

    const onVerify = async (values: MfaVerifyFormSchema) => {
        setSubmitting(true)
        try {
            const resp = await apiVerifyMfa({
                challengeToken,
                code: values.code,
                channel: selectedChannel,
            })
            if (resp.data?.accessToken) {
                completeMfaSignIn(resp.data.accessToken, email)
                return
            }
            setMessage?.('Unable to verify code')
        } catch (error) {
            setMessage?.(
                error instanceof TooManyRequestsError
                    ? 'Too many attempts — please wait a minute before trying again.'
                    : error instanceof Error
                      ? error.message
                      : 'Unable to verify code',
            )
        } finally {
            setSubmitting(false)
        }
    }

    return (
        <div className={className}>
            {channelOptions.length > 1 && (
                <div className="mb-6">
                    <p className="text-sm font-semibold mb-2">Verify using</p>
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

            {needsSendStep && (
                <div className="mb-4">
                    <Button
                        block
                        type="button"
                        variant="default"
                        loading={isSending}
                        disabled={cooldown > 0}
                        onClick={handleSendCode}
                    >
                        {cooldown > 0
                            ? `Resend code in ${cooldown}s`
                            : `Send code via ${mfaChannelLabel(selectedChannel)}`}
                    </Button>
                </div>
            )}

            <Form onSubmit={handleSubmit(onVerify)}>
                <FormItem
                    label="Verification code"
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
                    {isSubmitting ? 'Verifying...' : 'Verify'}
                </Button>
            </Form>
        </div>
    )
}

export default MfaVerifyForm
