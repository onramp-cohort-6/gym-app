import { useMemo } from 'react'
import DataTable from '@/kit/shared/DataTable'
import Button from '@/kit/ui/Button'
import Tag from '@/kit/ui/Tag'
import Tooltip from '@/kit/ui/Tooltip'
import {
    PiToggleRightDuotone,
    PiUserPlusDuotone,
    PiUsersDuotone,
} from 'react-icons/pi'
import type { ColumnDef } from '@tanstack/react-table'
import type { IWorkspace } from '@/domain/interfaces/IWorkspace'
import type { WorkspacesTableSectionProps } from '../../interfaces'

const WorkspacesTableSection = ({
    workspaces,
    total,
    tableData,
    loading,
    onManageMembers,
    onViewMembers,
    onManageFeatures,
    onSort,
    onPageChange,
}: WorkspacesTableSectionProps) => {
    const columns: ColumnDef<IWorkspace>[] = useMemo(
        () => [
            {
                id: 'name',
                header: 'Name',
                cell: ({ row }) => (
                    <div className="flex items-center gap-2">
                        <span className="font-medium text-sm">
                            {row.original.name}
                        </span>
                        {!row.original.isActive && (
                            <Tag className="text-xs bg-red-100 text-red-700">
                                Suspended
                            </Tag>
                        )}
                    </div>
                ),
            },
            {
                id: 'admins',
                header: 'Admins',
                cell: ({ row }) => {
                    const admins = row.original.admins
                    if (admins.length === 0) {
                        return (
                            <span className="text-gray-400 italic text-sm">
                                —
                            </span>
                        )
                    }
                    return (
                        <div className="flex flex-col">
                            {admins.map((admin) => (
                                <span key={admin.userId} className="text-sm">
                                    {[admin.firstName, admin.lastName]
                                        .filter(Boolean)
                                        .join(' ') || admin.email}
                                </span>
                            ))}
                        </div>
                    )
                },
            },
            {
                id: 'actions',
                header: '',
                cell: ({ row }) => (
                    <div className="flex items-center gap-1">
                        <Tooltip title="View members">
                            <Button
                                size="sm"
                                variant="plain"
                                icon={<PiUsersDuotone />}
                                onClick={() => onViewMembers(row.original)}
                            />
                        </Tooltip>
                        <Tooltip title="Features">
                            <Button
                                size="sm"
                                variant="plain"
                                icon={<PiToggleRightDuotone />}
                                onClick={() => onManageFeatures(row.original)}
                            />
                        </Tooltip>
                        <Tooltip title="Add member">
                            <Button
                                size="sm"
                                variant="plain"
                                icon={<PiUserPlusDuotone />}
                                onClick={() => onManageMembers(row.original)}
                            />
                        </Tooltip>
                    </div>
                ),
            },
        ],
        [onManageMembers, onViewMembers, onManageFeatures],
    )

    return (
        <DataTable
            columns={columns}
            data={workspaces}
            loading={loading}
            noData={workspaces.length === 0}
            onPaginationChange={onPageChange}
            onSort={(param) =>
                onSort({
                    key: String(param.key),
                    order: param.order as 'asc' | 'desc',
                })
            }
            pagingData={{
                total,
                pageIndex: tableData.pageIndex,
                pageSize: tableData.pageSize,
            }}
        />
    )
}

export default WorkspacesTableSection
