import { useMemo } from 'react'
import DataTable from '@/kit/shared/DataTable'
import DebounceInput from '@/kit/shared/DebouceInput'
import type { ColumnDef } from '@tanstack/react-table'
import type { IPermission } from '@/domain/interfaces/IPermission'
import type { AllPermissionsSectionProps } from '../../interfaces'

const AllPermissionsSection = ({
    permissions,
    total,
    tableData,
    loading,
    onSearch,
    onSort,
    onPageChange,
    onPageSizeChange,
}: AllPermissionsSectionProps) => {
    const columns: ColumnDef<IPermission>[] = useMemo(
        () => [
            {
                id: 'name',
                header: 'Permission',
                cell: ({ row }) => (
                    <code className="text-xs bg-gray-100 dark:bg-gray-700 px-1.5 py-0.5 rounded font-mono">
                        {row.original.name}
                    </code>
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
        ],
        [],
    )

    return (
        <>
            <div className="mb-4">
                <DebounceInput
                    placeholder="Search permissions..."
                    onChange={(e) => onSearch(e.target.value)}
                />
            </div>
            <DataTable
                columns={columns}
                data={permissions}
                loading={loading}
                noData={permissions.length === 0}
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
        </>
    )
}

export default AllPermissionsSection
