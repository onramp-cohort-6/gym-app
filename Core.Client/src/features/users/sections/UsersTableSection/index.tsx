import { useMemo } from 'react'
import { workspaceLabel } from '@/utils/workspaceLabel'
import DataTable from '@/kit/shared/DataTable'
import Avatar from '@/kit/ui/Avatar'
import Tag from '@/kit/ui/Tag'
import Checkbox from '@/kit/ui/Checkbox'
import Button from '@/kit/ui/Button'
import Tooltip from '@/kit/ui/Tooltip'
import {
    PiEyeDuotone,
    PiPencilDuotone,
    PiTrashDuotone,
    PiLockKeyDuotone,
    PiProhibitDuotone,
    PiCheckCircleDuotone,
    PiArrowCounterClockwiseDuotone,
} from 'react-icons/pi'
import type { ColumnDef } from '@tanstack/react-table'
import type { IUser } from '@/domain/interfaces/IUser'
import type { UsersTableSectionProps } from '../../interfaces'

const UsersTableSection = ({
    users,
    roles,
    workspaces,
    total,
    tableData,
    selectedUsers,
    loading,
    isSuperAdmin,
    currentUserId,
    pendingUserIds,
    onView,
    onEdit,
    onDelete,
    onRestore,
    onResetPassword,
    onToggleActive,
    onSort,
    onPageChange,
    onSelectOne,
}: UsersTableSectionProps) => {
    const roleMap = useMemo(
        () => new Map(roles.map((r) => [r.id, r.name])),
        [roles],
    )

    const workspaceMap = useMemo(
        () => new Map(workspaces.map((w) => [w.id, workspaceLabel(w)])),
        [workspaces],
    )

    const columns: ColumnDef<IUser>[] = useMemo(
        () => [
            // Bulk selection exists only for the bulk-delete footer — a
            // platform-admin-only action, so the column is too.
            ...(isSuperAdmin
                ? [
                      {
                          id: 'select',
                          header: '',
                          size: 48,
                          cell: ({ row }: { row: { original: IUser } }) => (
                              <Checkbox
                                  checked={selectedUsers.includes(
                                      row.original.id,
                                  )}
                                  onChange={() => onSelectOne(row.original.id)}
                              />
                          ),
                      } satisfies ColumnDef<IUser>,
                  ]
                : []),
            {
                id: 'firstName',
                header: 'User',
                cell: ({ row }) => {
                    const fullName = [
                        row.original.firstName,
                        row.original.lastName,
                    ]
                        .filter(Boolean)
                        .join(' ')
                    return (
                        <div className="flex items-center gap-3 -ml-3">
                            <Avatar
                                src={row.original.avatarUrl || undefined}
                                size={36}
                                shape="circle"
                            />
                            <div>
                                <div className="flex items-center gap-2">
                                    <p className="font-medium text-sm">
                                        {fullName || (
                                            <span className="text-gray-400 italic">
                                                —
                                            </span>
                                        )}
                                    </p>
                                    {row.original.isPlatformAdmin && (
                                        <Tag className="text-xs">
                                            Platform admin
                                        </Tag>
                                    )}
                                </div>
                                <p className="text-xs text-gray-500">
                                    {row.original.email}
                                </p>
                            </div>
                        </div>
                    )
                },
            },
            {
                id: 'roleId',
                header: 'Role',
                cell: ({ row }) => (
                    <span className="text-sm">
                        {roleMap.get(row.original.roleId) ??
                            row.original.roleId}
                    </span>
                ),
            },
            {
                id: 'workspaceId',
                header: 'Workspace',
                cell: ({ row }) => (
                    <span className="text-sm">
                        {row.original.workspaceId ? (
                            (workspaceMap.get(row.original.workspaceId) ??
                            row.original.workspaceId)
                        ) : (
                            <span className="text-gray-400 italic">—</span>
                        )}
                    </span>
                ),
            },
            {
                id: 'isActive',
                header: 'Status',
                cell: ({ row }) => {
                    if (row.original.isDeleted) {
                        return (
                            <Tag className="bg-red-100 text-red-700">
                                Deleted
                            </Tag>
                        )
                    }
                    return (
                        <Tag
                            className={
                                row.original.isActive
                                    ? 'bg-emerald-100 text-emerald-700'
                                    : 'bg-gray-100 text-gray-500'
                            }
                        >
                            {row.original.isActive ? 'Active' : 'Inactive'}
                        </Tag>
                    )
                },
            },
            {
                id: 'actions',
                header: '',
                cell: ({ row }) => {
                    const isSelf = row.original.id === currentUserId
                    const isTargetSuperAdmin = row.original.isPlatformAdmin
                    const isDeleted = row.original.isDeleted
                    const isDeactivating = row.original.isActive
                    const isPending = pendingUserIds.has(row.original.id)

                    return (
                        <div className="flex items-center gap-1">
                            <Tooltip title={isSelf ? 'My Profile' : 'View'}>
                                <Button
                                    size="sm"
                                    variant="plain"
                                    icon={<PiEyeDuotone />}
                                    onClick={() => onView(row.original)}
                                />
                            </Tooltip>
                            {/* Edit/reset/activate/delete/restore are all
                                platform-admin-only identity writes. */}
                            {isSuperAdmin && (
                                <Tooltip title="Edit">
                                    <Button
                                        size="sm"
                                        variant="plain"
                                        icon={<PiPencilDuotone />}
                                        onClick={() => onEdit(row.original)}
                                    />
                                </Tooltip>
                            )}
                            {isSuperAdmin && (
                                <Tooltip
                                    title={
                                        isTargetSuperAdmin
                                            ? 'Platform admin accounts cannot be reset from here'
                                            : 'Reset Password'
                                    }
                                >
                                    <Button
                                        size="sm"
                                        variant="plain"
                                        disabled={isTargetSuperAdmin}
                                        icon={<PiLockKeyDuotone />}
                                        onClick={() =>
                                            onResetPassword(row.original)
                                        }
                                    />
                                </Tooltip>
                            )}
                            {isSuperAdmin && !isDeleted && (
                                <Tooltip
                                    title={
                                        isTargetSuperAdmin
                                            ? 'Platform admin accounts cannot be deactivated here'
                                            : isDeactivating && isSelf
                                              ? 'You cannot deactivate your own account'
                                              : isDeactivating
                                                ? 'Deactivate'
                                                : 'Activate'
                                    }
                                >
                                    <Button
                                        size="sm"
                                        variant="plain"
                                        disabled={
                                            isTargetSuperAdmin ||
                                            (isDeactivating && isSelf)
                                        }
                                        loading={isPending}
                                        customColorClass={() =>
                                            isDeactivating
                                                ? 'text-amber-500 hover:text-amber-600 hover:bg-amber-50'
                                                : 'text-emerald-500 hover:text-emerald-600 hover:bg-emerald-50'
                                        }
                                        icon={
                                            isDeactivating ? (
                                                <PiProhibitDuotone />
                                            ) : (
                                                <PiCheckCircleDuotone />
                                            )
                                        }
                                        onClick={() =>
                                            onToggleActive(row.original)
                                        }
                                    />
                                </Tooltip>
                            )}
                            {isSuperAdmin && !isDeleted && (
                                <Tooltip
                                    title={
                                        isSelf
                                            ? 'You cannot delete your own account'
                                            : isTargetSuperAdmin
                                              ? 'Super admins cannot be deleted'
                                              : 'Delete'
                                    }
                                >
                                    <Button
                                        size="sm"
                                        variant="plain"
                                        disabled={isSelf || isTargetSuperAdmin}
                                        icon={<PiTrashDuotone />}
                                        onClick={() => onDelete(row.original)}
                                    />
                                </Tooltip>
                            )}
                            {isSuperAdmin && isDeleted && (
                                <Tooltip title="Restore">
                                    <Button
                                        size="sm"
                                        variant="plain"
                                        loading={isPending}
                                        customColorClass={() =>
                                            'text-emerald-500 hover:text-emerald-600 hover:bg-emerald-50'
                                        }
                                        icon={
                                            <PiArrowCounterClockwiseDuotone />
                                        }
                                        onClick={() => onRestore(row.original)}
                                    />
                                </Tooltip>
                            )}
                        </div>
                    )
                },
            },
        ],
        [
            roleMap,
            workspaceMap,
            selectedUsers,
            isSuperAdmin,
            currentUserId,
            pendingUserIds,
            onSelectOne,
            onView,
            onEdit,
            onResetPassword,
            onToggleActive,
            onDelete,
            onRestore,
        ],
    )

    return (
        <DataTable
            columns={columns}
            data={users}
            loading={loading}
            noData={users.length === 0}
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

export default UsersTableSection
