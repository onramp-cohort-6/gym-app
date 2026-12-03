import { useCallback, useEffect, useState } from 'react'
import {
    apiDeleteSentNotification,
    apiGetSentNotificationDetail,
    apiGetSentNotifications,
} from '@/infrastructure/api/notificationApi'
import type {
    ISentNotification,
    ISentNotificationDetail,
} from '@/domain/interfaces/INotification'
import type { NotificationsSentState } from '../interfaces'

export default function useNotificationsSentState(): NotificationsSentState {
    const [notifications, setNotifications] = useState<ISentNotification[]>([])
    const [loading, setLoading] = useState(false)

    const [selectedId, setSelectedId] = useState<string | null>(null)
    const [detail, setDetail] = useState<ISentNotificationDetail | null>(null)
    const [detailLoading, setDetailLoading] = useState(false)

    const load = useCallback(async () => {
        setLoading(true)
        try {
            const res = await apiGetSentNotifications()
            setNotifications(res.data ?? [])
        } finally {
            setLoading(false)
        }
    }, [])

    useEffect(() => {
        void load()
    }, [load])

    const handleSelectRow = async (id: string) => {
        setSelectedId(id)
        setDetailLoading(true)
        try {
            const res = await apiGetSentNotificationDetail(id)
            setDetail(res.data ?? null)
        } finally {
            setDetailLoading(false)
        }
    }

    const handleCloseDetail = () => {
        setSelectedId(null)
        setDetail(null)
    }

    const handleDelete = async (id: string) => {
        await apiDeleteSentNotification(id)
        setNotifications((prev) => prev.filter((n) => n.id !== id))
        if (selectedId === id) {
            handleCloseDetail()
        }
    }

    return {
        notifications,
        loading,
        selectedId,
        detail,
        detailLoading,
        handleSelectRow,
        handleCloseDetail,
        handleDelete,
    }
}
