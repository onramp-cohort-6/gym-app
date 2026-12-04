import { useCallback, useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { useSessionUser } from '@/store/authStore'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import {
    apiGetPushDevices,
    apiRegisterPushDevice,
    apiRemovePushDevice,
    apiSendTestPush,
} from '@/infrastructure/api/pushDeviceApi'
import type { IPushDevice } from '@/infrastructure/api/pushDeviceApi'
import {
    clearRegisteredMarker,
    describeBrowser,
    getNotificationPermission,
    getWebPushSupport,
    readRegisteredMarker,
    releaseWebPushToken,
    requestWebPushToken,
    writeRegisteredMarker,
} from '@/infrastructure/push/webPush'
import type { BrowserPushStatus } from './interfaces'

const notify = (title: string, type: 'success' | 'danger' | 'warning') =>
    toast.push(<Notification title={title} type={type} />, {
        placement: 'top-center',
    })

/**
 * State for the "Push devices" tab. `enabled` is false while the feature is flagged coming soon (or the
 * push service is not active): then nothing is fetched, no Firebase code is loaded and no action can
 * send a request. The permission prompt only ever runs from `enableOnThisBrowser`, which a button click calls.
 */
export default function usePushDevices(enabled: boolean) {
    const { t } = useTranslation()
    const userId = useSessionUser((state) => state.user.userId)
    const [devices, setDevices] = useState<IPushDevice[]>([])
    const [isLoading, setIsLoading] = useState(false)
    const [isBusy, setIsBusy] = useState(false)
    const [permission, setPermission] = useState(getNotificationPermission)
    const [thisDeviceId, setThisDeviceId] = useState<string | null>(null)

    /** The registry id of this browser, when this user registered it here and the server still lists it. */
    const syncThisDevice = useCallback(
        (list: IPushDevice[]) => {
            const marker = readRegisteredMarker()
            const own =
                marker && marker.userId === userId
                    ? list.find((device) => device.id === marker.deviceId)
                    : undefined
            // A marker whose device is gone (removed elsewhere, or pruned by the server) is stale.
            if (marker && marker.userId === userId && !own) {
                clearRegisteredMarker()
            }
            setThisDeviceId(own?.id ?? null)
        },
        [userId],
    )

    const load = useCallback(async () => {
        setIsLoading(true)
        try {
            const list = (await apiGetPushDevices()).data ?? []
            setDevices(list)
            syncThisDevice(list)
        } catch (error) {
            showApiErrorToast(error, 'Unable to load your devices')
        } finally {
            setIsLoading(false)
        }
    }, [syncThisDevice])

    useEffect(() => {
        if (enabled) void load()
    }, [enabled, load])

    const browserStatus: BrowserPushStatus = (() => {
        const support = getWebPushSupport()
        if (support !== 'supported') return support
        if (permission === 'denied') return 'denied'
        return thisDeviceId ? 'enabled' : 'ready'
    })()

    const enableOnThisBrowser = async () => {
        if (!enabled || browserStatus !== 'ready') return
        setIsBusy(true)
        try {
            const result = await requestWebPushToken()
            setPermission(getNotificationPermission())
            if (result.status !== 'ok') {
                if (result.status === 'denied') {
                    notify(t('pushRegistration.toast.denied'), 'warning')
                } else if (result.status === 'dismissed') {
                    notify(t('pushRegistration.toast.dismissed'), 'warning')
                } else {
                    notify(t('pushRegistration.toast.failed'), 'danger')
                }
                return
            }

            const device = (
                await apiRegisterPushDevice(
                    result.token,
                    'web',
                    describeBrowser(),
                )
            ).data
            if (device && userId) {
                writeRegisteredMarker({ userId, deviceId: device.id })
            }
            notify(t('pushRegistration.toast.enabled'), 'success')
            await load()
        } catch (error) {
            showApiErrorToast(error, t('pushRegistration.toast.failed'))
        } finally {
            setIsBusy(false)
        }
    }

    const remove = async (id: string) => {
        if (!enabled) return
        setIsBusy(true)
        try {
            await apiRemovePushDevice(id)
            // The server entry is gone; now drop this browser's token and worker if it was this device.
            if (id === thisDeviceId) {
                await releaseWebPushToken()
                clearRegisteredMarker()
                setThisDeviceId(null)
            }
            notify('Device removed', 'success')
            await load()
        } catch (error) {
            showApiErrorToast(error, 'Unable to remove the device')
        } finally {
            setIsBusy(false)
        }
    }

    const sendTest = async (id?: string) => {
        if (!enabled) return
        setIsBusy(true)
        try {
            const result = (await apiSendTestPush(id)).data
            if (result && result.delivered > 0) {
                notify(
                    `Test sent to ${result.delivered} of ${result.attempted} device(s)`,
                    'success',
                )
            } else {
                notify('The test could not be delivered', 'warning')
            }
            // A device whose token the provider rejected is removed by the server.
            if (result && result.pruned > 0) await load()
        } catch (error) {
            showApiErrorToast(error, 'Unable to send the test')
        } finally {
            setIsBusy(false)
        }
    }

    return {
        devices,
        isLoading,
        isBusy,
        browserStatus,
        thisDeviceId,
        enableOnThisBrowser,
        remove,
        sendTest,
    }
}
