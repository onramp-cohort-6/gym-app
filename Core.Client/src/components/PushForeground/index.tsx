import { useEffect } from 'react'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { isFeatureAvailable } from '@/configs/features.config'
import { useMePolicy } from '@/hooks/useMePolicy'
import { useSessionUser } from '@/store/authStore'
import {
    getNotificationPermission,
    getWebPushSupport,
    onForegroundPush,
    readRegisteredMarker,
} from '@/infrastructure/push/webPush'

/**
 * Shows push messages that arrive while the app is visible as a toast: the service worker posts them to
 * the visible page instead of showing a system notification (it shows one when no page is visible).
 * Renders nothing. It listens only when ALL hold: the `pushDevices` flag is `available`, the
 * `notificationPush` capability is on, this browser supports push, permission was already granted, and
 * this browser is registered for the signed-in user. Otherwise it does nothing at all. It never loads
 * the Firebase chunk.
 */
const PushForeground = () => {
    const { isEnabled } = useMePolicy()
    const userId = useSessionUser((state) => state.user.userId)
    const active =
        isFeatureAvailable('pushDevices') && isEnabled('notificationPush')

    useEffect(() => {
        if (!active || !userId) return
        if (
            getWebPushSupport() !== 'supported' ||
            getNotificationPermission() !== 'granted' ||
            readRegisteredMarker()?.userId !== userId
        ) {
            return
        }

        let cancelled = false
        let unsubscribe: (() => void) | undefined
        void onForegroundPush((message) => {
            toast.push(
                <Notification title={message.title} type="info">
                    {message.body}
                </Notification>,
                { placement: 'top-end' },
            )
        })
            .then((stop) => {
                if (cancelled) stop()
                else unsubscribe = stop
            })
            .catch(() => undefined)

        return () => {
            cancelled = true
            unsubscribe?.()
        }
    }, [active, userId])

    return null
}

export default PushForeground
