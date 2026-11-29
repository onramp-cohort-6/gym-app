import { useMemo } from 'react'
import classNames from 'classnames'
import DataTable from '@/kit/shared/DataTable'
import Button from '@/kit/ui/Button'
import Tag from '@/kit/ui/Tag'
import Tooltip from '@/kit/ui/Tooltip'
import {
    PiCheckDuotone,
    PiArchiveDuotone,
    PiTrashDuotone,
} from 'react-icons/pi'
import type { ColumnDef } from '@tanstack/react-table'
import type {
    INotification,
    NotificationType,
} from '@/domain/interfaces/INotification'
import type { NotificationsTableProps } from '../../interfaces'
import { formatApiDateTime } from '@/utils/parseApiDate'

const typeMeta: Record<NotificationType, { label: string; className: string }> =
    {
        Info: {
            label: 'Info',
            className:
                'border-sky-200 bg-sky-50 text-sky-700 dark:border-sky-800 dark:bg-sky-950 dark:text-sky-200',
        },
        Success: {
            label: 'Success',
            className:
                'border-emerald-200 bg-emerald-50 text-emerald-700 dark:border-emerald-800 dark:bg-emerald-950 dark:text-emerald-200',
        },
        Warning: {
            label: 'Warning',
            className:
                'border-amber-200 bg-amber-50 text-amber-800 dark:border-amber-800 dark:bg-amber-950 dark:text-amber-200',
        },
        Error: {
            label: 'Error',
            className:
                'border-red-200 bg-red-50 text-red-700 dark:border-red-800 dark:bg-red-950 dark:text-red-200',
        },
        Announcement: {
            label: 'Announcement',
            className:
                'border-purple-200 bg-purple-50 text-purple-700 dark:border-purple-800 dark:bg-purple-950 dark:text-purple-200',
        },
    }

const NotificationsTable = ({
    notifications,
    total,
    loading,
    tableData,
    onPageChange,
    onMarkRead,
    onArchive,
    onDelete,
}: NotificationsTableProps) => {
    const columns: ColumnDef<INotification>[] = useMemo(
        () => [
            {
                id: 'type',
                header: 'Type',
                cell: ({ row }) => {
                    // Defensive: the backend's actual `type` value may not
                    // match one of the literals we assume — fall back to a
                    // neutral tag instead of crashing the whole table.
                    const meta = typeMeta[row.original.type] ?? {
                        label: row.original.type,
                        className:
                            'border-gray-200 bg-gray-50 text-gray-700 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-200',
                    }
                    return (
                        <div
                            className={classNames(
                                'pl-3 -ml-3 border-l-4',
                                row.original.isRead
                                    ? 'border-l-transparent'
                                    : 'border-l-amber-400',
                            )}
                        >
                            <Tag
                                className={classNames('border', meta.className)}
                            >
                                {meta.label}
                            </Tag>
                        </div>
                    )
                },
            },
            {
                id: 'title',
                header: 'Title',
                cell: ({ row }) => (
                    <div className="min-w-[280px]">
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
                id: 'received',
                header: 'Received',
                cell: ({ row }) => (
                    <span className="text-sm text-gray-600 dark:text-gray-300">
                        {formatApiDateTime(row.original.deliveredAt)}
                    </span>
                ),
            },
            {
                id: 'status',
                header: 'Status',
                cell: ({ row }) => (
                    <Tag
                        className={classNames(
                            'border',
                            row.original.isRead
                                ? 'border-gray-200 bg-gray-50 text-gray-700 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-200'
                                : 'border-amber-200 bg-amber-50 text-amber-800 dark:border-amber-800 dark:bg-amber-950 dark:text-amber-200',
                        )}
                    >
                        {row.original.isRead ? 'Read' : 'Unread'}
                    </Tag>
                ),
            },
            {
                id: 'actions',
                header: '',
                cell: ({ row }) => (
                    <div className="flex items-center gap-1">
                        {!row.original.isRead && (
                            <Tooltip title="Mark read">
                                <Button
                                    size="sm"
                                    variant="plain"
                                    icon={<PiCheckDuotone />}
                                    onClick={() => onMarkRead(row.original.id)}
                                />
                            </Tooltip>
                        )}
                        {!row.original.isArchived && (
                            <Tooltip title="Archive">
                                <Button
                                    size="sm"
                                    variant="plain"
                                    icon={<PiArchiveDuotone />}
                                    onClick={() => onArchive(row.original.id)}
                                />
                            </Tooltip>
                        )}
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
        [onArchive, onDelete, onMarkRead],
    )

    return (
        <div className="rounded-xl border border-gray-200 dark:border-gray-700">
            <DataTable
                columns={columns}
                data={notifications}
                loading={loading}
                noData={notifications.length === 0}
                pagingData={{
                    total,
                    pageIndex: tableData.pageIndex,
                    pageSize: tableData.pageSize,
                }}
                onPaginationChange={onPageChange}
            />
        </div>
    )
}

export default NotificationsTable
