import { useMemo } from 'react'
import dayjs from 'dayjs'
import DataTable from '@/kit/shared/DataTable'
import type { ColumnDef } from '@tanstack/react-table'
import type { IActivityLog } from '@/domain/interfaces/IActivityLog'
import type { ActivityTableSectionProps } from '../../interfaces'
import { parseApiDate } from '@/utils/parseApiDate'

const ActivityTableSection = ({
    logs,
    total,
    loading,
    tableData,
    onSort,
    onPageChange,
    onPageSizeChange,
}: ActivityTableSectionProps) => {
    const columns: ColumnDef<IActivityLog>[] = useMemo(
        () => [
            {
                id: 'actor',
                header: 'Actor',
                cell: ({ row }) => (
                    <div>
                        <p className="font-medium text-sm">
                            {row.original.actorEmail ?? (
                                <span className="text-gray-400 italic">—</span>
                            )}
                        </p>
                        <p className="text-xs text-gray-500">
                            {row.original.actorDisplayName ?? (
                                <span className="text-gray-400 italic">—</span>
                            )}
                        </p>
                    </div>
                ),
            },
            {
                id: 'action',
                header: 'Action',
                cell: ({ row }) => (
                    <span className="text-sm">{row.original.action}</span>
                ),
            },
            {
                id: 'entityType',
                header: 'Entity Type',
                cell: ({ row }) => (
                    <span className="text-sm">{row.original.entityType}</span>
                ),
            },
            {
                id: 'entityId',
                header: 'Entity ID',
                cell: ({ row }) => (
                    <span className="text-sm">{row.original.entityId}</span>
                ),
            },
            {
                id: 'ipAddress',
                header: 'IP Address',
                cell: ({ row }) => (
                    <span className="text-sm">
                        {row.original.ipAddress ?? (
                            <span className="text-gray-400 italic">—</span>
                        )}
                    </span>
                ),
            },
            {
                id: 'createdAt',
                header: 'Date/Time',
                cell: ({ row }) => (
                    <span className="text-sm text-gray-500">
                        {dayjs(parseApiDate(row.original.createdAt)).format(
                            'YYYY-MM-DD HH:mm',
                        )}
                    </span>
                ),
            },
        ],
        [],
    )

    return (
        <DataTable
            columns={columns}
            data={logs}
            loading={loading}
            noData={logs.length === 0}
            pagingData={{
                total,
                pageIndex: tableData.pageIndex,
                pageSize: tableData.pageSize,
            }}
            onPaginationChange={onPageChange}
            onSelectChange={onPageSizeChange}
            onSort={(param) =>
                onSort({
                    key: String(param.key),
                    order: param.order as 'asc' | 'desc',
                })
            }
        />
    )
}

export default ActivityTableSection
