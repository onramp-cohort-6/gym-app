import { useMemo } from 'react'
import { useTranslation } from 'react-i18next'
import DataTable from '@/kit/shared/DataTable'
import Button from '@/kit/ui/Button'
import Tag from '@/kit/ui/Tag'
import Tooltip from '@/kit/ui/Tooltip'
import {
    PiPauseCircleDuotone,
    PiPlayCircleDuotone,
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
    onSuspend,
    onReactivate,
    onSort,
    onPageChange,
}: WorkspacesTableSectionProps) => {
    const { t } = useTranslation()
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
                        {row.original.isSuspended && (
                            <Tooltip
                                title={
                                    row.original.suspensionReason ||
                                    t('workspaceSuspension.tag')
                                }
                            >
                                <Tag className="text-xs bg-red-100 text-red-700">
                                    {t('workspaceSuspension.tag')}
                                </Tag>
                            </Tooltip>
                        )}
                        {!row.original.isActive && (
                            <Tag className="text-xs bg-amber-100 text-amber-700">
                                {t('workspaceSuspension.deactivatedTag')}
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
                        {row.original.isSuspended ? (
                            <Tooltip
                                title={t('workspaceSuspension.reactivate')}
                            >
                                <Button
                                    size="sm"
                                    variant="plain"
                                    icon={<PiPlayCircleDuotone />}
                                    onClick={() => onReactivate(row.original)}
                                />
                            </Tooltip>
                        ) : (
                            <Tooltip title={t('workspaceSuspension.suspend')}>
                                <Button
                                    size="sm"
                                    variant="plain"
                                    icon={<PiPauseCircleDuotone />}
                                    onClick={() => onSuspend(row.original)}
                                />
                            </Tooltip>
                        )}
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
        [
            onManageMembers,
            onViewMembers,
            onManageFeatures,
            onSuspend,
            onReactivate,
            t,
        ],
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
