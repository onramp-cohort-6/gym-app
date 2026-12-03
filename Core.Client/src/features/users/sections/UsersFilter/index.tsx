import { useState } from 'react'
import { workspaceLabel } from '@/utils/workspaceLabel'
import Drawer from '@/kit/ui/Drawer'
import Checkbox from '@/kit/ui/Checkbox'
import Button from '@/kit/ui/Button'
import type { UsersFilterProps } from '../../interfaces'

const UsersFilter = ({
    open,
    filterData,
    roles,
    workspaces,
    onClose,
    onApply,
}: UsersFilterProps) => {
    const [localStatus, setLocalStatus] = useState<string[]>(filterData.status)
    const [localRoleId, setLocalRoleId] = useState<string[]>(filterData.roleId)
    const [localWorkspaceId, setLocalWorkspaceId] = useState<string[]>(
        filterData.workspaceId,
    )

    const toggle = (
        val: string,
        list: string[],
        setList: (fn: (prev: string[]) => string[]) => void,
    ) => {
        setList((prev) =>
            prev.includes(val) ? prev.filter((s) => s !== val) : [...prev, val],
        )
    }

    const handleReset = () => {
        setLocalStatus([])
        setLocalRoleId([])
        setLocalWorkspaceId([])
        onApply({ status: [], roleId: [], workspaceId: [] })
    }

    return (
        <Drawer
            isOpen={open}
            onClose={onClose}
            onRequestClose={onClose}
            title="Filter"
        >
            <div className="p-4 flex flex-col gap-6">
                <div>
                    <p className="font-medium mb-2">Status</p>
                    <div className="flex flex-col gap-2">
                        <Checkbox
                            checked={localStatus.includes('active')}
                            onChange={() =>
                                toggle('active', localStatus, setLocalStatus)
                            }
                        >
                            Active
                        </Checkbox>
                        <Checkbox
                            checked={localStatus.includes('inactive')}
                            onChange={() =>
                                toggle('inactive', localStatus, setLocalStatus)
                            }
                        >
                            Inactive
                        </Checkbox>
                    </div>
                </div>
                {roles.length > 0 && (
                    <div>
                        <p className="font-medium mb-2">Role</p>
                        <div className="flex flex-col gap-2">
                            {roles.map((role) => (
                                <Checkbox
                                    key={role.id}
                                    checked={localRoleId.includes(role.id)}
                                    onChange={() =>
                                        toggle(
                                            role.id,
                                            localRoleId,
                                            setLocalRoleId,
                                        )
                                    }
                                >
                                    {role.name}
                                </Checkbox>
                            ))}
                        </div>
                    </div>
                )}
                {workspaces.length > 0 && (
                    <div>
                        <p className="font-medium mb-2">Workspace</p>
                        <div className="flex flex-col gap-2">
                            {workspaces.map((workspace) => (
                                <Checkbox
                                    key={workspace.id}
                                    checked={localWorkspaceId.includes(
                                        workspace.id,
                                    )}
                                    onChange={() =>
                                        toggle(
                                            workspace.id,
                                            localWorkspaceId,
                                            setLocalWorkspaceId,
                                        )
                                    }
                                >
                                    {workspaceLabel(workspace)}
                                </Checkbox>
                            ))}
                        </div>
                    </div>
                )}
            </div>
            <div className="flex justify-end gap-2 px-4 pb-4">
                <Button onClick={handleReset}>Reset</Button>
                <Button
                    variant="solid"
                    onClick={() =>
                        onApply({
                            status: localStatus,
                            roleId: localRoleId,
                            workspaceId: localWorkspaceId,
                        })
                    }
                >
                    Apply
                </Button>
            </div>
        </Drawer>
    )
}

export default UsersFilter
