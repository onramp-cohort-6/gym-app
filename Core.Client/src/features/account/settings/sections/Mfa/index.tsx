import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { QRCodeSVG } from 'qrcode.react'
import Alert from '@/kit/ui/Alert'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Tag from '@/kit/ui/Tag'
import Tooltip from '@/kit/ui/Tooltip'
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
import RecoveryCodesPanel from './RecoveryCodesPanel'
import type { MfaSectionProps } from '../../interfaces'

const MfaSection = ({
    isBusy,
    pendingChannel,
    provisioningUri,
    totpSecret,
    recoveryCodes,
    status,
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

    const [disableChannel, setDisableChannel] =
        useState<MfaChannelValue | null>(null)
    const [disablePassword, setDisablePassword] = useState('')
    const [disableCode, setDisableCode] = useState('')

    const [regenPassword, setRegenPassword] = useState('')
    const [regenCode, setRegenCode] = useState('')

    const enabledChannels = status?.enabledChannels ?? []
    const anyEnabled = enabledChannels.length > 0

    /** Why a channel that is offered still cannot be switched on yet, or null when it can. */
    const prerequisiteHint = (channel: MfaChannelValue): string | null => {
        if (!status) return null
        if (channel === 1 && !status.hasEmail)
            return t('policy.mfaSetup.needsEmail')
        if ((channel === 2 || channel === 3) && !status.hasPhoneNumber)
            return t('policy.mfaSetup.needsPhone')
        if (
            (channel === 2 || channel === 3) &&
            status.hasConfirmedPhoneNumber === false
        )
            return t('policy.mfaSetup.needsPhoneConfirmed')
        if (channel === 4 && !status.hasDevicePushToken)
            return t('policy.mfaSetup.needsPush')
        return null
    }

    const handleConfirm = async () => {
        if (pendingChannel === null || confirmCode.length < 6) return
        await onConfirm(pendingChannel, confirmCode)
        setConfirmCode('')
    }

    const closeDisable = () => {
        setDisableChannel(null)
        setDisablePassword('')
        setDisableCode('')
    }

    const handleDisable = async () => {
        if (disableChannel === null) return
        try {
            await onDisable(
                disableChannel,
                disablePassword || undefined,
                disableCode || undefined,
            )
            closeDisable()
        } catch {
            // The hook already toasted the failure; keep the form open so the user can retry.
            setDisablePassword('')
            setDisableCode('')
        }
    }

    const handleRegenerate = async () => {
        try {
            await onRegenerateRecoveryCodes(
                regenPassword || undefined,
                regenCode || undefined,
            )
            setRegenPassword('')
            setRegenCode('')
        } catch {
            setRegenPassword('')
            setRegenCode('')
        }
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
                <RecoveryCodesPanel
                    codes={recoveryCodes}
                    onDismiss={onDismissRecoveryCodes}
                />
            )}

            <AdaptiveCard>
                <h5 className="mb-1">{t('policy.mfaSetup.title')}</h5>
                <p className="text-sm text-gray-400 mb-6">
                    {t('policy.mfaSetup.intro')}
                </p>

                {pendingChannel !== null ? (
                    <div className="border border-gray-200 dark:border-gray-700 rounded-xl p-4 mb-4">
                        <p className="font-medium mb-2">
                            {t('policy.mfaSetup.confirmTitle', {
                                channel: mfaChannelLabel(pendingChannel),
                            })}
                        </p>
                        {pendingChannel === MFA_CHANNEL_TOTP && (
                            <div className="mb-3 text-sm space-y-3">
                                <p className="text-gray-500">
                                    {t('policy.mfaSetup.totpScan')}
                                </p>
                                {provisioningUri && (
                                    <div className="inline-block bg-white p-3 rounded-lg">
                                        <QRCodeSVG
                                            value={provisioningUri}
                                            size={168}
                                            title={t('policy.mfaSetup.qrTitle')}
                                        />
                                    </div>
                                )}
                                {totpSecret && (
                                    <div>
                                        <p className="text-gray-500 mb-1">
                                            {t('policy.mfaSetup.totpManual')}
                                        </p>
                                        <p className="font-mono bg-gray-50 dark:bg-gray-800 rounded-lg p-2 break-all select-all">
                                            {totpSecret}
                                        </p>
                                    </div>
                                )}
                            </div>
                        )}
                        {pendingChannel !== MFA_CHANNEL_TOTP && (
                            <p className="text-sm text-gray-500 mb-3">
                                {t('policy.mfaSetup.codeSent')}
                            </p>
                        )}
                        <FormItem label={t('policy.mfaSetup.confirmLabel')}>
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
                                {t('policy.mfaSetup.confirm')}
                            </Button>
                            <Button
                                variant="default"
                                size="sm"
                                onClick={onCancelEnrollment}
                            >
                                {t('policy.mfaSetup.cancel')}
                            </Button>
                        </div>
                    </div>
                ) : (
                    <div className="mb-2">
                        {offeredChannels.length === 0 && !anyEnabled && (
                            <p className="text-sm text-gray-500 mb-3">
                                {t('policy.mfaSetup.noneOffered')}
                            </p>
                        )}
                        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                            {MFA_CHANNEL_OPTIONS.map((option) => {
                                const isOn = enabledChannels.includes(
                                    option.value,
                                )
                                const isOffered = offeredChannels.includes(
                                    option.value,
                                )
                                const isUnavailable =
                                    unavailableChannels.includes(option.value)
                                const hint = isOn
                                    ? null
                                    : prerequisiteHint(option.value)
                                return (
                                    <div
                                        key={option.value}
                                        className="flex flex-col gap-2 border border-gray-200 dark:border-gray-700 rounded-xl p-3"
                                    >
                                        <div className="flex items-center justify-between gap-2">
                                            <span className="flex items-center gap-2">
                                                {option.label}
                                                {status && (
                                                    <Tag className="text-xs">
                                                        {isOn
                                                            ? t(
                                                                  'policy.mfaSetup.on',
                                                              )
                                                            : t(
                                                                  'policy.mfaSetup.off',
                                                              )}
                                                    </Tag>
                                                )}
                                            </span>
                                            {isOn ? (
                                                <Button
                                                    size="sm"
                                                    variant="default"
                                                    onClick={() =>
                                                        setDisableChannel(
                                                            option.value,
                                                        )
                                                    }
                                                >
                                                    {t(
                                                        'policy.mfaSetup.disable',
                                                    )}
                                                </Button>
                                            ) : (
                                                <Button
                                                    size="sm"
                                                    variant="default"
                                                    loading={isBusy}
                                                    disabled={
                                                        !isOffered ||
                                                        hint !== null
                                                    }
                                                    onClick={() =>
                                                        onEnable(option.value)
                                                    }
                                                >
                                                    {t(
                                                        'policy.mfaSetup.enable',
                                                    )}
                                                </Button>
                                            )}
                                        </div>
                                        {!isOn && isUnavailable && (
                                            <Tooltip
                                                title={t(
                                                    'policy.mfa.unavailableHint',
                                                )}
                                            >
                                                <span className="text-xs text-gray-400">
                                                    {t(
                                                        'policy.mfa.currentlyUnavailable',
                                                    )}
                                                </span>
                                            </Tooltip>
                                        )}
                                        {!isOn && isOffered && hint && (
                                            <span className="text-xs text-gray-400">
                                                {hint}
                                            </span>
                                        )}
                                    </div>
                                )
                            })}
                        </div>
                    </div>
                )}
            </AdaptiveCard>

            {disableChannel !== null && (
                <AdaptiveCard>
                    <h5 className="mb-1">
                        {t('policy.mfaSetup.disableTitle', {
                            channel: mfaChannelLabel(disableChannel),
                        })}
                    </h5>
                    <p className="text-sm text-gray-400 mb-4">
                        {t('policy.mfaSetup.disableHint')}
                    </p>
                    <FormContainer>
                        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                            <FormItem label={t('policy.mfaSetup.password')}>
                                <PasswordInput
                                    value={disablePassword}
                                    placeholder={t(
                                        'policy.mfaSetup.passwordPlaceholder',
                                    )}
                                    onChange={(e) =>
                                        setDisablePassword(e.target.value)
                                    }
                                />
                            </FormItem>
                            <FormItem label={t('policy.mfaSetup.orCode')}>
                                <Input
                                    value={disableCode}
                                    placeholder={t(
                                        'policy.mfaSetup.codePlaceholder',
                                    )}
                                    onChange={(e) =>
                                        setDisableCode(e.target.value)
                                    }
                                />
                            </FormItem>
                        </div>
                        <div className="flex gap-2">
                            <Button
                                variant="solid"
                                loading={isBusy}
                                disabled={!disablePassword && !disableCode}
                                onClick={handleDisable}
                            >
                                {t('policy.mfaSetup.disable')}
                            </Button>
                            <Button variant="default" onClick={closeDisable}>
                                {t('policy.mfaSetup.cancel')}
                            </Button>
                        </div>
                    </FormContainer>
                </AdaptiveCard>
            )}

            <AdaptiveCard>
                <h5 className="mb-1">{t('policy.mfaSetup.recovery.title')}</h5>
                <p className="text-sm text-gray-400 mb-4">
                    {status
                        ? t('policy.mfaSetup.recovery.remaining', {
                              count: status.recoveryCodesRemaining,
                          })
                        : t('policy.mfaSetup.recovery.hint')}
                </p>
                {status && !anyEnabled ? (
                    <p className="text-sm text-gray-500">
                        {t('policy.mfaSetup.recovery.needsMethod')}
                    </p>
                ) : (
                    <FormContainer>
                        <p className="text-sm text-gray-400 mb-4">
                            {t('policy.mfaSetup.recovery.regenerateHint')}
                        </p>
                        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                            <FormItem label={t('policy.mfaSetup.password')}>
                                <PasswordInput
                                    value={regenPassword}
                                    placeholder={t(
                                        'policy.mfaSetup.passwordPlaceholder',
                                    )}
                                    onChange={(e) =>
                                        setRegenPassword(e.target.value)
                                    }
                                />
                            </FormItem>
                            <FormItem
                                label={t('policy.mfaSetup.recovery.orTotp')}
                            >
                                <Input
                                    value={regenCode}
                                    placeholder={t(
                                        'policy.mfaSetup.codePlaceholder',
                                    )}
                                    onChange={(e) =>
                                        setRegenCode(e.target.value)
                                    }
                                />
                            </FormItem>
                        </div>
                        <Button
                            variant="default"
                            loading={isBusy}
                            disabled={!regenPassword && !regenCode}
                            onClick={handleRegenerate}
                        >
                            {t('policy.mfaSetup.recovery.regenerate')}
                        </Button>
                    </FormContainer>
                )}
            </AdaptiveCard>
        </div>
    )
}

export default MfaSection
