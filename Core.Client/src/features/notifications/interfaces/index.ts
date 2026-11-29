import type {
    INotification,
    NotificationFilter,
} from '@/domain/interfaces/INotification'

export type NotificationsTableData = {
    pageIndex: number
    pageSize: number
}

export interface NotificationsState {
    notifications: INotification[]
    total: number
    unreadCount: number
    loading: boolean
    filter: NotificationFilter
    tableData: NotificationsTableData

    handleFilterChange: (filter: NotificationFilter) => void
    handlePageChange: (page: number) => void
    handleMarkRead: (id: string) => Promise<void>
    handleMarkAllRead: () => Promise<void>
    handleArchive: (id: string) => Promise<void>
    handleDelete: (id: string) => Promise<void>
}

export interface NotificationsFilterBarProps {
    filter: NotificationFilter
    onChange: (filter: NotificationFilter) => void
}

export interface NotificationsTableProps {
    notifications: INotification[]
    total: number
    loading: boolean
    tableData: NotificationsTableData
    onPageChange: (page: number) => void
    onMarkRead: (id: string) => void
    onArchive: (id: string) => void
    onDelete: (id: string) => void
}
