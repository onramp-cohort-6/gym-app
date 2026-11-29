import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Dialog from '@/kit/ui/Dialog'
import Tag from '@/kit/ui/Tag'
import Alert from '@/kit/ui/Alert'
import Skeleton from '@/kit/ui/Skeleton'
import PasswordInput from '@/kit/shared/PasswordInput'
import { MFA_CHANNEL_WIRE_NAMES } from '@/infrastructure/api/platformApi'
import type { MfaChannelsSectionProps } from '../../interfaces'
import { mfaChannelLabel } from '@/domain/constants/mfaChannel.constant'

const MfaChannelsSection = ({
    channels,
    isLoading,
    pending,
    needsRetire,
    isSubmitting,
    retireDays,
    onOpen,
    onClose,
    onSubmit,
}: MfaChannelsSectionProps) => {
    const { t } = useTranslation()
    const [password, setPassword] = useState('')

    // A fresh dialog starts with an empty password.
    useEffect(() => {
        setPassword('')
    }, [pending?.state.channel, pending?.turnOn])

    return (
        <div>
            {isLoading && channels.length === 0 && (
                <div className="flex flex-col gap-3">
                    {[0, 1, 2].map((i) => (
                        <Skeleton key={i} height={72} className="rounded-lg" />
                    ))}
                </div>
            )}
            <div className="flex flex-col gap-3">
                {channels.map((c) => {
                    const value = MFA_CHANNEL_WIRE_NAMES[c.channel]
                    return (
                        <div
                            key={c.channel}
                            className="flex flex-wrap items-center justify-between gap-3 rounded-lg border p-4"
                        >
                            <div>
                                <div className="font-semibold">
                                    {value === undefined
                                        ? c.channel
                                        : mfaChannelLabel(value)}
                                </div>
                                <div className="mt-1 flex flex-wrap gap-2">
                                    <Tag>
                                        {c.enabled
                                            ? t('platform.mfa.on')
                                            : t('platform.mfa.off')}
                                    </Tag>
                                    {!c.serviceActive && (
                                        <Tag>
                                            {t('platform.mfa.serviceInactive')}
                                        </Tag>
                                    )}
                                    {c.retiringDeadline && (
                                        <Tag>
                                            {t('platform.mfa.retiringUntil', {
                                                date: c.retiringDeadline,
                                            })}
                                        </Tag>
                                    )}
                                </div>
                                {c.reason && (
                                    <div className="mt-1 text-xs">
                                        {t(`platform.mfa.reason.${c.reason}`, {
                                            defaultValue: c.reason,
                                        })}
                                    </div>
                                )}
                            </div>
                            {c.enabled ? (
                                <Button
                                    size="sm"
                                    onClick={() => onOpen(c, false)}
                                >
                                    {t('platform.mfa.turnOff')}
                                </Button>
                            ) : (
                                <Button
                                    size="sm"
                                    variant="solid"
                                    disabled={!c.canEnable}
                                    onClick={() => onOpen(c, true)}
                                >
                                    {t('platform.mfa.turnOn')}
                                </Button>
                            )}
                        </div>
                    )
                })}
            </div>

            <Dialog
                isOpen={pending !== null}
                onClose={onClose}
                onRequestClose={onClose}
            >
                {pending && (
                    <div>
                        <h5 className="mb-2">
                            {pending.turnOn
                                ? t('platform.mfa.dialog.onTitle')
                                : t('platform.mfa.dialog.offTitle')}{' '}
                            — {mfaChannelLabel(pending.value)}
                        </h5>
                        {pending.impact && !pending.turnOn && (
                            <Alert
                                className="mb-3"
                                type={
                                    pending.impact.stranded > 0
                                        ? 'warning'
                                        : 'info'
                                }
                            >
                                {t('platform.mfa.dialog.impact', {
                                    affected: pending.impact.affected,
                                    stranded: pending.impact.stranded,
                                })}
                            </Alert>
                        )}
                        {needsRetire && (
                            <Alert className="mb-3" type="warning">
                                {needsRetire}{' '}
                                {t('platform.mfa.dialog.retireHint', {
                                    days: retireDays,
                                })}
                            </Alert>
                        )}
                        <label className="mb-1 block text-sm font-semibold">
                            {t('platform.mfa.dialog.password')}
                        </label>
                        <PasswordInput
                            value={password}
                            autoComplete="current-password"
                            onChange={(e) => setPassword(e.target.value)}
                        />
                        <div className="mt-4 flex justify-end gap-2">
                            <Button onClick={onClose}>
                                {t('platform.mfa.dialog.cancel')}
                            </Button>
                            {needsRetire ? (
                                <Button
                                    variant="solid"
                                    loading={isSubmitting}
                                    disabled={!password}
                                    onClick={() => onSubmit(password, true)}
                                >
                                    {t('platform.mfa.dialog.retire', {
                                        days: retireDays,
                                    })}
                                </Button>
                            ) : (
                                <Button
                                    variant="solid"
                                    loading={isSubmitting}
                                    disabled={!password}
                                    onClick={() => onSubmit(password, false)}
                                >
                                    {t('platform.mfa.dialog.confirm')}
                                </Button>
                            )}
                        </div>
                    </div>
                )}
            </Dialog>
        </div>
    )
}

export default MfaChannelsSection
