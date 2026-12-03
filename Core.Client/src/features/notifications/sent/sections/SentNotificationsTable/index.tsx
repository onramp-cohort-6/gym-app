import { useMemo } from 'react'
import DataTable from '@/kit/shared/DataTable'
import Button from '@/kit/ui/Button'
import Tag from '@/kit/ui/Tag'
import Tooltip from '@/kit/ui/Tooltip'
import { PiEyeDuotone, PiTrashDuotone } from 'react-icons/pi'
import type { ColumnDef } from '@tanstack/react-table'
import type {
    ISentNotification,
    NotificationType,
    TargetScope,
} from '@/domain/interfaces/INotification'
import type { SentNotificationsTableProps } from '../../interfaces'
import { formatApiDateTime } from '@/utils/parseApiDate'

const typeClass: Record<NotificationType, string> = {
    Info: 'border-sky-200 bg-sky-50 text-sky-700 dark:border-sky-800 dark:bg-sky-950 dark:text-sky-200',
    Success:
        'border-emerald-200 bg-emerald-50 text-emerald-700 dark:border-emerald-800 dark:bg-emerald-950 dark:text-emerald-200',
    Warning:
        'border-amber-200 bg-amber-50 text-amber-800 dark:border-amber-800 dark:bg-amber-950 dark:text-amber-200',
    Error: 'border-red-200 bg-red-50 text-red-700 dark:border-red-800 dark:bg-red-950 dark:text-red-200',
    Announcement:
        'border-purple-200 bg-purple-50 text-purple-700 dark:border-purple-800 dark:bg-purple-950 dark:text-purple-200',
}

const scopeLabel: Record<TargetScope, string> = {
    All: 'All',
    ByWorkspace: 'By Workspace',
    ByUser: 'By User',
}

const SentNotificationsTable = ({
    notifications,
    loading,
    onView,
    onDelete,
}: SentNotificationsTableProps) => {
    const columns: ColumnDef<ISentNotification>[] = useMemo(
        () => [
            {
                id: 'title',
                header: 'Title',
                cell: ({ row }) => (
                    <div className="min-w-[260px]">
                        <div className="font-medium text-sm line-clamp-1">
                            {row.original.title}
                        </div>
                        <div className="text-sm text-gray-500 dark:text-gray-300 line-clamp-2">
                            {row.original.body}
                        </div>
                    </div>
                ),
            },
            {
                id: 'type',
                header: 'Type',
                cell: ({ row }) => (
                    <Tag className={`border ${typeClass[row.original.type]}`}>
                        {row.original.type}
                    </Tag>
                ),
            },
            {
                id: 'scope',
                header: 'Scope',
                cell: ({ row }) => (
                    <span className="text-sm">
                        {scopeLabel[row.original.targetScope]}
                    </span>
                ),
            },
            {
                id: 'recipients',
                header: 'Recipients',
                cell: ({ row }) => (
                    <span className="text-sm">
                        {row.original.recipientCount}
                    </span>
                ),
            },
            {
                id: 'readPct',
                header: 'Read %',
                cell: ({ row }) => {
                    const total = row.original.recipientCount || 0
                    const pct =
                        total === 0
                            ? 0
                            : Math.round((row.original.readCount / total) * 100)
                    return <span className="text-sm">{pct}%</span>
                },
            },
            {
                id: 'sentAt',
                header: 'Sent At',
                cell: ({ row }) => (
                    <span className="text-sm text-gray-600 dark:text-gray-300">
                        {row.original.sentAt
                            ? formatApiDateTime(row.original.sentAt)
                            : '—'}
                    </span>
                ),
            },
            {
                id: 'actions',
                header: '',
                cell: ({ row }) => (
                    <div className="flex items-center gap-1">
                        <Tooltip title="View detail">
                            <Button
                                size="sm"
                                variant="plain"
                                icon={<PiEyeDuotone />}
                                onClick={() => onView(row.original.id)}
                            />
                        </Tooltip>
                        <Tooltip title="Delete">
                            <Button
                                size="sm"
                                variant="plain"
                                icon={<PiTrashDuotone />}
                                onClick={() => onDelete(row.original.id)}
                            />
                        </Tooltip>
                    </div>
                ),
            },
        ],
        [onDelete, onView],
    )

    return (
        <DataTable
            columns={columns}
            data={notifications}
            loading={loading}
            noData={notifications.length === 0}
            pagingData={{
                total: notifications.length,
                pageIndex: 1,
                pageSize: 50,
            }}
        />
    )
}

export default SentNotificationsTable
