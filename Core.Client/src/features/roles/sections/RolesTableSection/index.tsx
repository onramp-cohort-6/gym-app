import { useMemo } from 'react'
import DataTable from '@/kit/shared/DataTable'
import Button from '@/kit/ui/Button'
import Tooltip from '@/kit/ui/Tooltip'
import { PiPencilDuotone, PiTrashDuotone, PiKeyDuotone } from 'react-icons/pi'
import { isFeatureAvailable } from '@/configs/features.config'
import { ComingSoonBadge } from '@/components/ComingSoon'
import type { ColumnDef } from '@tanstack/react-table'
import type { IRole } from '@/domain/interfaces/IRole'
import type { RolesTableSectionProps } from '../../interfaces'

const getLevelLabel = (level: number) => {
    if (level === 0) return 'SuperAdmin'
    if (level === 1) return 'Admin'
    return 'User'
}

const RolesTableSection = ({
    roles,
    total,
    tableData,
    loading,
    onEdit,
    onAssign,
    onDelete,
    onSort,
    onPageChange,
}: RolesTableSectionProps) => {
    // DELETE /roles/{id} doesn't exist on the backend — the button stays
    // visible, disabled + badged, until the flag flips.
    const deleteAvailable = isFeatureAvailable('roleDelete')
    const columns: ColumnDef<IRole>[] = useMemo(
        () => [
            {
                id: 'name',
                header: 'Name',
                cell: ({ row }) => (
                    <span className="font-medium text-sm">
                        {row.original.name}
                    </span>
                ),
            },
            {
                id: 'description',
                header: 'Description',
                cell: ({ row }) => (
                    <span className="text-sm text-gray-500">
                        {row.original.description ?? (
                            <span className="text-gray-400 italic">—</span>
                        )}
                    </span>
                ),
            },
            {
                id: 'level',
                header: 'Level',
                cell: ({ row }) => (
                    <span className="text-sm">
                        {getLevelLabel(row.original.level)}
                    </span>
                ),
            },
            {
                id: 'actions',
                header: '',
                cell: ({ row }) => (
                    <div className="flex items-center gap-1">
                        <Tooltip title="Edit">
                            <Button
                                size="sm"
                                variant="plain"
                                icon={<PiPencilDuotone />}
                                onClick={() => onEdit(row.original)}
                            />
                        </Tooltip>
                        <Tooltip title="Assign Permissions">
                            <Button
                                size="sm"
                                variant="plain"
                                icon={<PiKeyDuotone />}
                                onClick={() => onAssign(row.original)}
                            />
                        </Tooltip>
                        <Tooltip title="Delete">
                            <Button
                                size="sm"
                                variant="plain"
                                icon={<PiTrashDuotone />}
                                disabled={!deleteAvailable}
                                onClick={() => onDelete(row.original)}
                            />
                        </Tooltip>
                        {!deleteAvailable && (
                            <ComingSoonBadge feature="roleDelete" />
                        )}
                    </div>
                ),
            },
        ],
        [onEdit, onAssign, onDelete, deleteAvailable],
    )

    return (
        <DataTable
            columns={columns}
            data={roles}
            loading={loading}
            noData={roles.length === 0}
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

export default RolesTableSection
