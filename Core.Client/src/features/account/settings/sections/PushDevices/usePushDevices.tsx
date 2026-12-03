import { useCallback, useEffect, useState } from 'react'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import {
    apiGetPushDevices,
    apiRemovePushDevice,
    apiSendTestPush,
} from '@/infrastructure/api/pushDeviceApi'
import type { IPushDevice } from '@/infrastructure/api/pushDeviceApi'

const notify = (title: string, type: 'success' | 'danger' | 'warning') =>
    toast.push(<Notification title={title} type={type} />, {
        placement: 'top-center',
    })

/**
 * State for the "Push devices" tab. `enabled` is false while the feature is flagged coming soon (or the
 * push service is not active): then nothing is fetched and no action can send a request.
 */
export default function usePushDevices(enabled: boolean) {
    const [devices, setDevices] = useState<IPushDevice[]>([])
    const [isLoading, setIsLoading] = useState(false)
    const [isBusy, setIsBusy] = useState(false)

    const load = useCallback(async () => {
        setIsLoading(true)
        try {
            setDevices((await apiGetPushDevices()).data ?? [])
        } catch (error) {
            showApiErrorToast(error, 'Unable to load your devices')
        } finally {
            setIsLoading(false)
        }
    }, [])

    useEffect(() => {
        if (enabled) void load()
    }, [enabled, load])

    const remove = async (id: string) => {
        if (!enabled) return
        setIsBusy(true)
        try {
            await apiRemovePushDevice(id)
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

    return { devices, isLoading, isBusy, remove, sendTest }
}
