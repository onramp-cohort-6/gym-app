import { useEffect, useRef } from 'react'
import * as signalR from '@microsoft/signalr'
import { useNotificationStore } from '@/store/notificationStore'
import { useSessionUser } from '@/store/authStore'
import { useScopeEpoch } from '@/auth/sessionLifecycle'
import { isLiveScopedConnection } from '@/hooks/scopeGuards'
import {
    hubAccessToken,
    hubRetryPolicy,
    startWithRetry,
} from '@/hooks/hubReconnect'
import { emitRealtimeEvent, GYM_HUB_EVENT_NAMES } from '@/hooks/realtimeEvents'
import endpointConfig from '@/configs/endpoint.config'
import {
    apiGetUnreadCount,
    toAppNotification,
} from '@/infrastructure/api/notificationApi'
import type { NotificationWire } from '@/infrastructure/api/notificationApi'
import type { INotification } from '@/domain/interfaces/INotification'

type HubCallbacks = {
    onNewNotification?: (notification: INotification) => void
    onDeleted?: (id: string) => void
}

export function useNotificationHub(callbacks?: HubCallbacks) {
    const setUnreadCount = useNotificationStore((s) => s.setUnreadCount)
    const increment = useNotificationStore((s) => s.increment)
    const signedIn = useSessionUser((s) => s.session.signedIn)
    // Rebuilt at every session boundary: the hub's server-side stream is
    // scoped by the token at connect time, so a connection opened before a
    // scope or identity change would keep pushing the old scope's events.
    const epoch = useScopeEpoch()
    // The live connection and the epoch it was opened under, kept together
    // so stale-event guards compare against the right baseline.
    const liveRef = useRef<{
        connection: signalR.HubConnection
        epoch: number
    } | null>(null)
    // Handlers are registered once per connection, but props change between
    // renders; read them through a ref so a stale closure is never called.
    const callbacksRef = useRef(callbacks)
    useEffect(() => {
        callbacksRef.current = callbacks
    })

    useEffect(() => {
        if (!signedIn) return

        const connectEpoch = epoch
        const baseUrl = import.meta.env.VITE_API_BASE_URL ?? '/api'
        const hubUrl = `${baseUrl}${endpointConfig.notificationsHub}`

        const connection = new signalR.HubConnectionBuilder()
            .withUrl(hubUrl, {
                accessTokenFactory: hubAccessToken,
                skipNegotiation: false,
            })
            .withAutomaticReconnect(hubRetryPolicy)
            .configureLogging(signalR.LogLevel.Warning)
            .build()

        // Events may still arrive after a boundary until stop() resolves, and
        // the ref may already point at the NEW connection. Only the
        // still-current, same-epoch connection may write.
        const live = () =>
            isLiveScopedConnection(
                liveRef.current?.connection,
                connection,
                connectEpoch,
            )

        connection.on('notification.new', (wire: NotificationWire) => {
            if (!live()) return
            increment()
            const notification = toAppNotification(wire)
            callbacksRef.current?.onNewNotification?.(notification)
            emitRealtimeEvent('notification.new', notification)
        })

        connection.on('notification.deleted', (id: string) => {
            if (!live()) return
            callbacksRef.current?.onDeleted?.(id)
            emitRealtimeEvent('notification.deleted', id)
        })

        connection.on(
            'notification.unread-count',
            ({ count }: { count: number }) => {
                if (!live()) return
                setUnreadCount(count)
            },
        )

        GYM_HUB_EVENT_NAMES.forEach((name) => {
            connection.on(name, (payload) => {
                if (!live()) return
                emitRealtimeEvent(name, payload)
            })
        })

        // Events sent while the hub was away are lost, so pages read again.
        const catchUp = () => {
            if (!live()) return
            emitRealtimeEvent('reconnected', undefined)
            apiGetUnreadCount()
                .then((res) => {
                    if (live() && res.data) setUnreadCount(res.data.count)
                })
                .catch(() => {
                    // The header's own polling corrects the badge.
                })
        }
        connection.onreconnected(catchUp)

        liveRef.current = { connection, epoch: connectEpoch }
        const cancelStart = startWithRetry(connection, catchUp)

        return () => {
            cancelStart()
            if (liveRef.current?.connection === connection) {
                liveRef.current = null
            }
            connection.stop().catch(() => {})
        }
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [signedIn, epoch])

    const markRead = (id: string) => {
        const live = liveRef.current
        if (
            !live ||
            !isLiveScopedConnection(
                live.connection,
                live.connection,
                live.epoch,
            )
        )
            return
        live.connection.invoke('MarkRead', id).catch(() => {})
    }

    const markAllRead = () => {
        const live = liveRef.current
        if (
            !live ||
            !isLiveScopedConnection(
                live.connection,
                live.connection,
                live.epoch,
            )
        )
            return
        live.connection.invoke('MarkAllRead').catch(() => {})
    }

    return { markRead, markAllRead }
}
