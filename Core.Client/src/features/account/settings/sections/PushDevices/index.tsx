import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import ConfirmDialog from '@/kit/shared/ConfirmDialog'
import Loading from '@/kit/shared/Loading'
import Button from '@/kit/ui/Button'
import Tag from '@/kit/ui/Tag'
import { ComingSoonNotice } from '@/components/ComingSoon'
import { isFeatureAvailable } from '@/configs/features.config'
import { useMePolicy } from '@/hooks/useMePolicy'
import { formatApiDateTime } from '@/utils/parseApiDate'
import type { IPushDevice } from '@/infrastructure/api/pushDeviceApi'
import usePushDevices from './usePushDevices'

const PLATFORM_LABEL: Record<IPushDevice['platform'], string> = {
    web: 'Browser',
    android: 'Android',
    ios: 'iOS',
}

/**
 * Settings tab "Push devices" (Phase 7): turn push on for this browser, and the devices registered for
 * the account, with remove and a test send. While the feature is flagged coming soon, or the push
 * service is not active, it renders a notice and makes no request and loads no Firebase code.
 */
const PushDevicesSection = () => {
    const { t } = useTranslation()
    const { isEnabled } = useMePolicy()
    const flagged = !isFeatureAvailable('pushDevices')
    const serviceActive = isEnabled('notificationPush')
    const available = !flagged && serviceActive
    const state = usePushDevices(available)
    const [removeTarget, setRemoveTarget] = useState<IPushDevice | null>(null)

    if (flagged) {
        return <ComingSoonNotice feature="pushDevices" title="Push devices" />
    }

    if (!serviceActive) {
        return (
            <AdaptiveCard>
                <h5 className="mb-2">Push devices</h5>
                <p className="text-sm text-gray-500">
                    Push notifications are not switched on for this app, so
                    there is nothing to manage here.
                </p>
            </AdaptiveCard>
        )
    }

    return (
        <AdaptiveCard>
            <div className="flex items-start justify-between gap-4 mb-6">
                <div>
                    <h5 className="mb-2">Push devices</h5>
                    <p className="text-sm text-gray-500">
                        Browsers and phones that receive push notifications for
                        your account.
                    </p>
                </div>
                <Button
                    size="sm"
                    loading={state.isBusy}
                    disabled={state.devices.length === 0}
                    onClick={() => void state.sendTest()}
                >
                    Send a test
                </Button>
            </div>

            <div className="p-3 mb-6 border rounded-lg flex items-center justify-between gap-4">
                <div>
                    <div className="font-semibold">
                        {t('pushRegistration.thisBrowser')}
                    </div>
                    <div className="text-sm text-gray-500">
                        {t(`pushRegistration.status.${state.browserStatus}`)}
                    </div>
                </div>
                {state.browserStatus === 'ready' && (
                    <Button
                        size="sm"
                        variant="solid"
                        loading={state.isBusy}
                        onClick={() => void state.enableOnThisBrowser()}
                    >
                        {t('pushRegistration.enable')}
                    </Button>
                )}
                {state.browserStatus === 'enabled' && state.thisDeviceId && (
                    <Button
                        size="sm"
                        disabled={state.isBusy}
                        onClick={() => {
                            const own = state.devices.find(
                                (device) => device.id === state.thisDeviceId,
                            )
                            if (own) setRemoveTarget(own)
                        }}
                    >
                        {t('pushRegistration.disable')}
                    </Button>
                )}
            </div>

            <Loading loading={state.isLoading}>
                {state.devices.length === 0 ? (
                    <p className="text-sm text-gray-500">
                        No devices are registered yet.
                    </p>
                ) : (
                    <div className="flex flex-col gap-3">
                        {state.devices.map((device) => (
                            <div
                                key={device.id}
                                className="flex items-center justify-between gap-4 p-3 border rounded-lg"
                            >
                                <div>
                                    <div className="font-semibold flex items-center gap-2">
                                        {device.name ??
                                            PLATFORM_LABEL[device.platform]}
                                        <Tag className="text-xs">
                                            {PLATFORM_LABEL[device.platform]}
                                        </Tag>
                                        {device.id === state.thisDeviceId && (
                                            <Tag className="text-xs">
                                                {t(
                                                    'pushRegistration.thisDevice',
                                                )}
                                            </Tag>
                                        )}
                                    </div>
                                    <div className="text-sm text-gray-500">
                                        Last seen{' '}
                                        {formatApiDateTime(device.lastSeenAt)} (
                                        {device.tokenHint})
                                    </div>
                                </div>
                                <div className="flex gap-2">
                                    <Button
                                        size="sm"
                                        disabled={state.isBusy}
                                        onClick={() =>
                                            void state.sendTest(device.id)
                                        }
                                    >
                                        Test
                                    </Button>
                                    <Button
                                        size="sm"
                                        disabled={state.isBusy}
                                        onClick={() => setRemoveTarget(device)}
                                    >
                                        Remove
                                    </Button>
                                </div>
                            </div>
                        ))}
                    </div>
                )}
            </Loading>
            <ConfirmDialog
                isOpen={removeTarget !== null}
                type="danger"
                title="Remove this device?"
                confirmText="Remove"
                cancelText="Cancel"
                onClose={() => setRemoveTarget(null)}
                onCancel={() => setRemoveTarget(null)}
                onConfirm={() => {
                    const id = removeTarget?.id
                    setRemoveTarget(null)
                    if (id) void state.remove(id)
                }}
            >
                <p>
                    It will stop receiving push notifications until it registers
                    again.
                </p>
            </ConfirmDialog>
        </AdaptiveCard>
    )
}

export default PushDevicesSection
