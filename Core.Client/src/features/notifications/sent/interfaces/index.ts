import type {
    ISentNotification,
    ISentNotificationDetail,
} from '@/domain/interfaces/INotification'

export interface NotificationsSentState {
    notifications: ISentNotification[]
    loading: boolean

    selectedId: string | null
    detail: ISentNotificationDetail | null
    detailLoading: boolean

    handleSelectRow: (id: string) => Promise<void>
    handleCloseDetail: () => void
    handleDelete: (id: string) => Promise<void>
}

export interface SentNotificationsTableProps {
    notifications: ISentNotification[]
    loading: boolean
    onView: (id: string) => void
    onDelete: (id: string) => void
}

export interface SentNotificationDetailProps {
    open: boolean
    loading: boolean
    detail: ISentNotificationDetail | null
    onClose: () => void
}
