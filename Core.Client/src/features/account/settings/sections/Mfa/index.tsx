import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import Alert from '@/kit/ui/Alert'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Select from '@/kit/ui/Select'
import OtpInput from '@/kit/shared/OtpInput'
import PasswordInput from '@/kit/shared/PasswordInput'
import FormItem from '@/kit/ui/Form/FormItem'
import FormContainer from '@/kit/ui/Form/FormContainer'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import {
    MFA_CHANNEL_OPTIONS,
    MFA_CHANNEL_TOTP,
    mfaChannelLabel,
} from '@/domain/constants/mfaChannel.constant'
import type { MfaChannelValue } from '@/domain/constants/mfaChannel.constant'
import type { MfaSectionProps } from '../../interfaces'

const MfaSection = ({
    isBusy,
    pendingChannel,
    provisioningUri,
    totpSecret,
    recoveryCodes,
    onEnable,
    onConfirm,
    onCancelEnrollment,
    onDisable,
    onRegenerateRecoveryCodes,
    onDismissRecoveryCodes,
    offeredChannels,
    unavailableChannels,
    retiringChannel,
}: MfaSectionProps) => {
    const { t } = useTranslation()
    const [confirmCode, setConfirmCode] = useState('')

    const [disableChannel, setDisableChannel] = useState<MfaChannelValue>(
        MFA_CHANNEL_OPTIONS[0].value,
    )
    const [disablePassword, setDisablePassword] = useState('')
    const [disableCode, setDisableCode] = useState('')

    const [regenPassword, setRegenPassword] = useState('')
    const [regenCode, setRegenCode] = useState('')

    // "Disable a Method" always lists every channel, so a method that is no longer offered
    // (its service went inactive) can still be turned off — only the label notes it.
    const disableOptions = MFA_CHANNEL_OPTIONS.map((option) => ({
        value: option.value,
        label: unavailableChannels.includes(option.value)
            ? `${option.label} (${t('policy.mfa.currentlyUnavailable')})`
            : option.label,
    }))

    const handleConfirm = async () => {
        if (pendingChannel === null || confirmCode.length < 6) return
        await onConfirm(pendingChannel, confirmCode)
        setConfirmCode('')
    }

    const handleDisable = async () => {
        await onDisable(
            disableChannel,
            disablePassword || undefined,
            disableCode || undefined,
        )
        setDisablePassword('')
        setDisableCode('')
    }

    const handleRegenerate = async () => {
        await onRegenerateRecoveryCodes(
            regenPassword || undefined,
            regenCode || undefined,
        )
        setRegenPassword('')
        setRegenCode('')
    }

    return (
        <div className="flex flex-col gap-4">
            {retiringChannel && (
                <Alert
                    showIcon
                    type="warning"
                    title={t('platform.mfa.banner.title')}
                >
                    {t('platform.mfa.banner.body', {
                        channel: mfaChannelLabel(retiringChannel.channel),
                        date: retiringChannel.deadline,
                    })}
                </Alert>
            )}
            {recoveryCodes && (
                <AdaptiveCard>
                    <Alert
                        showIcon
                        type="warning"
                        title="Save your recovery codes"
                    >
                        <p className="mb-3">
                            Each code can be used once to sign in if you lose
                            access to your two-factor method. They won&apos;t be
                            shown again.
                        </p>
                        <div className="grid grid-cols-2 gap-2 font-mono text-sm bg-gray-50 dark:bg-gray-800 rounded-lg p-3">
                            {recoveryCodes.map((code) => (
                                <span key={code}>{code}</span>
                            ))}
                        </div>
                        <Button
                            className="mt-3"
                            size="sm"
                            variant="solid"
                            onClick={onDismissRecoveryCodes}
                        >
                            I&apos;ve saved these
                        </Button>
                    </Alert>
                </AdaptiveCard>
            )}

            <AdaptiveCard>
                <h5 className="mb-1">Two-Factor Authentication</h5>
                <p className="text-sm text-gray-400 mb-6">
                    The backend doesn&apos;t currently report which methods are
                    already enabled for your account, so this list can&apos;t
                    show enabled/disabled status yet — actions below are safe to
                    retry regardless.
                </p>

                {pendingChannel !== null ? (
                    <div className="border border-gray-200 dark:border-gray-700 rounded-xl p-4 mb-4">
                        <p className="font-medium mb-2">
                            Confirm {mfaChannelLabel(pendingChannel)}
                        </p>
                        {pendingChannel === MFA_CHANNEL_TOTP && (
                            <div className="mb-3 text-sm space-y-2">
                                <p className="text-gray-500">
                                    Add this to your authenticator app, then
                                    enter the 6-digit code it generates.
                                </p>
                                {totpSecret && (
                                    <p className="font-mono bg-gray-50 dark:bg-gray-800 rounded-lg p-2 break-all">
                                        {totpSecret}
                                    </p>
                                )}
                                {provisioningUri && (
                                    <p className="text-xs text-gray-400 break-all">
                                        {provisioningUri}
                                    </p>
                                )}
                            </div>
                        )}
                        {pendingChannel !== MFA_CHANNEL_TOTP && (
                            <p className="text-sm text-gray-500 mb-3">
                                Enter the code sent to confirm this method.
                            </p>
                        )}
                        <FormItem label="Confirmation code">
                            <OtpInput
                                length={6}
                                value={confirmCode}
                                onChange={setConfirmCode}
                            />
                        </FormItem>
                        <div className="flex gap-2 mt-3">
                            <Button
                                variant="solid"
                                size="sm"
                                loading={isBusy}
                                disabled={confirmCode.length < 6}
                                onClick={handleConfirm}
                            >
                                Confirm
                            </Button>
                            <Button
                                variant="default"
                                size="sm"
                                onClick={onCancelEnrollment}
                            >
                                Cancel
                            </Button>
                        </div>
                    </div>
                ) : (
                    <div className="mb-6">
                        {offeredChannels.length === 0 && (
                            <p className="text-sm text-gray-500">
                                {t('policy.mfa.noneOffered')}
                            </p>
                        )}
                        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                            {MFA_CHANNEL_OPTIONS.filter((option) =>
                                offeredChannels.includes(option.value),
                            ).map((option) => (
                                <div
                                    key={option.value}
                                    className="flex items-center justify-between gap-2 border border-gray-200 dark:border-gray-700 rounded-xl p-3"
                                >
                                    <span>{option.label}</span>
                                    <Button
                                        size="sm"
                                        variant="default"
                                        loading={isBusy}
                                        onClick={() => onEnable(option.value)}
                                    >
                                        Enable
                                    </Button>
                                </div>
                            ))}
                        </div>
                    </div>
                )}
            </AdaptiveCard>

            <AdaptiveCard>
                <h5 className="mb-4">Disable a Method</h5>
                {unavailableChannels.length > 0 && (
                    <p className="text-sm text-gray-400 mb-4">
                        {t('policy.mfa.unavailableHint')}
                    </p>
                )}
                <FormContainer>
                    <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
                        <FormItem label="Method">
                            <Select<{ value: MfaChannelValue; label: string }>
                                options={disableOptions}
                                value={disableOptions.find(
                                    (o) => o.value === disableChannel,
                                )}
                                onChange={(opt) =>
                                    opt && setDisableChannel(opt.value)
                                }
                            />
                        </FormItem>
                        <FormItem label="Password">
                            <PasswordInput
                                value={disablePassword}
                                placeholder="Current password"
                                onChange={(e) =>
                                    setDisablePassword(e.target.value)
                                }
                            />
                        </FormItem>
                        <FormItem label="Or a current code">
                            <Input
                                value={disableCode}
                                placeholder="6-digit code"
                                onChange={(e) => setDisableCode(e.target.value)}
                            />
                        </FormItem>
                    </div>
                    <Button
                        variant="default"
                        loading={isBusy}
                        disabled={!disablePassword && !disableCode}
                        onClick={handleDisable}
                    >
                        Disable
                    </Button>
                </FormContainer>
            </AdaptiveCard>

            <AdaptiveCard>
                <h5 className="mb-4">Regenerate Recovery Codes</h5>
                <p className="text-sm text-gray-400 mb-4">
                    Invalidates any codes you were given before.
                </p>
                <FormContainer>
                    <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                        <FormItem label="Password">
                            <PasswordInput
                                value={regenPassword}
                                placeholder="Current password"
                                onChange={(e) =>
                                    setRegenPassword(e.target.value)
                                }
                            />
                        </FormItem>
                        <FormItem label="Or a TOTP code">
                            <Input
                                value={regenCode}
                                placeholder="6-digit code"
                                onChange={(e) => setRegenCode(e.target.value)}
                            />
                        </FormItem>
                    </div>
                    <Button
                        variant="default"
                        loading={isBusy}
                        disabled={!regenPassword && !regenCode}
                        onClick={handleRegenerate}
                    >
                        Regenerate
                    </Button>
                </FormContainer>
            </AdaptiveCard>
        </div>
    )
}

export default MfaSection
