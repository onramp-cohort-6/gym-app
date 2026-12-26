import { useCallback, useEffect, useMemo, useState } from 'react'
import {
    apiArchiveNotification,
    apiDeleteNotification,
    apiGetNotifications,
    apiGetUnreadCount,
    apiMarkAllRead,
    apiMarkRead,
} from '@/infrastructure/api/notificationApi'
import { useNotificationStore } from '@/store/notificationStore'
import { useRealtimeEvent } from '@/hooks/useRealtimeEvent'
import type {
    INotification,
    NotificationFilter,
} from '@/domain/interfaces/INotification'
import type { NotificationsState } from '../interfaces'

export default function useNotificationsState(): NotificationsState {
    const [all, setAll] = useState<INotification[]>([])
    const [total, setTotal] = useState(0)
    const [unreadCount, setUnreadCountLocal] = useState(0)
    const [loading, setLoading] = useState(false)
    const [filter, setFilter] = useState<NotificationFilter>('all')
    const [tableData, setTableData] = useState({ pageIndex: 1, pageSize: 20 })

    const setGlobalUnreadCount = useNotificationStore((s) => s.setUnreadCount)

    const getUnreadCount = async () => {
        const res = await apiGetUnreadCount()
        return res.data?.count ?? 0
    }

    const load = useCallback(async () => {
        setLoading(true)
        try {
            const res = await apiGetNotifications({
                page: tableData.pageIndex,
                pageSize: tableData.pageSize,
                filter,
            })

            setAll(res.data?.items ?? [])
            setTotal(res.data?.totalCount ?? 0)
            setUnreadCountLocal(res.data?.unreadCount ?? 0)
            if (typeof res.data?.unreadCount === 'number') {
                setGlobalUnreadCount(res.data.unreadCount)
            }
        } finally {
            setLoading(false)
        }
    }, [filter, setGlobalUnreadCount, tableData.pageIndex, tableData.pageSize])

    useEffect(() => {
        void load()
    }, [load])

    useRealtimeEvent('notification.new', () => void load())
    useRealtimeEvent('notification.deleted', () => void load())
    useRealtimeEvent('reconnected', () => void load())

    const handleFilterChange = (next: NotificationFilter) => {
        setFilter(next)
        setTableData((prev) => ({ ...prev, pageIndex: 1 }))
    }

    const handlePageChange = (page: number) => {
        setTableData((prev) => ({ ...prev, pageIndex: page }))
    }

    const handleMarkRead = async (id: string) => {
        await apiMarkRead(id)
        setAll((prev) =>
            prev.map((n) =>
                n.id === id
                    ? {
                          ...n,
                          isRead: true,
                          readAt: n.readAt ?? new Date().toISOString(),
                      }
                    : n,
            ),
        )

        const count = await getUnreadCount()
        setUnreadCountLocal(count)
        setGlobalUnreadCount(count)
    }

    const handleMarkAllRead = async () => {
        await apiMarkAllRead()
        setAll((prev) =>
            prev.map((n) =>
                n.isRead
                    ? n
                    : {
                          ...n,
                          isRead: true,
                          readAt: n.readAt ?? new Date().toISOString(),
                      },
            ),
        )
        await load()

        const count = await getUnreadCount()
        setUnreadCountLocal(count)
        setGlobalUnreadCount(count)
    }

    const handleArchive = async (id: string) => {
        await apiArchiveNotification(id)
        setAll((prev) =>
            prev.map((n) => (n.id === id ? { ...n, isArchived: true } : n)),
        )
        await load()
    }

    const handleDelete = async (id: string) => {
        await apiDeleteNotification(id)
        setAll((prev) => prev.filter((n) => n.id !== id))
        await load()

        const count = await getUnreadCount()
        setUnreadCountLocal(count)
        setGlobalUnreadCount(count)
    }

    const view = useMemo(() => all, [all])

    return {
        notifications: view,
        total,
        unreadCount,
        loading,
        filter,
        tableData,

        handleFilterChange,
        handlePageChange,
        handleMarkRead,
        handleMarkAllRead,
        handleArchive,
        handleDelete,
    }
}
