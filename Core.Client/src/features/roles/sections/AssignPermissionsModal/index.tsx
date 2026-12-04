import { useEffect, useMemo, useState } from 'react'
import Dialog from '@/kit/ui/Dialog'
import Button from '@/kit/ui/Button'
import Checkbox from '@/kit/ui/Checkbox'
import { isFeatureAvailable } from '@/configs/features.config'
import { ComingSoonBadge } from '@/components/ComingSoon'
import type { AssignPermissionsModalProps } from '../../interfaces'

type GroupedPermissions = Record<string, string[]>

const groupPermissions = (permissionNames: string[]): GroupedPermissions => {
    return permissionNames.reduce<GroupedPermissions>((acc, name) => {
        const key = name.includes('.') ? name.split('.')[0] : 'General'
        acc[key] = acc[key] ? [...acc[key], name] : [name]
        return acc
    }, {})
}

const AssignPermissionsModal = ({
    open,
    role,
    allPermissions,
    currentPermissionNames,
    onClose,
    onSubmit,
}: AssignPermissionsModalProps) => {
    const [selected, setSelected] = useState<string[]>([])
    const [submitting, setSubmitting] = useState(false)

    const grouped = useMemo(() => {
        const names = allPermissions.map((p) => p.name)
        const g = groupPermissions(names)
        const entries = Object.entries(g)
            .map(([k, v]) => [k, v.sort((a, b) => a.localeCompare(b))] as const)
            .sort(([a], [b]) => a.localeCompare(b))
        return entries
    }, [allPermissions])

    useEffect(() => {
        if (!open) return
        setSelected(currentPermissionNames)
    }, [open, role, currentPermissionNames])

    const toggle = (name: string) => {
        setSelected((prev) =>
            prev.includes(name)
                ? prev.filter((p) => p !== name)
                : [...prev, name],
        )
    }

    const handleSubmit = async () => {
        if (!role) return
        setSubmitting(true)
        try {
            await onSubmit(selected)
        } finally {
            setSubmitting(false)
        }
    }

    return (
        <Dialog isOpen={open} onClose={onClose} width={720}>
            <h5 className="mb-2 text-lg font-semibold">Assign Permissions</h5>
            <p className="text-gray-500 text-sm mb-4">
                Role:{' '}
                <span className="font-medium text-gray-800">{role?.name}</span>
            </p>

            {!isFeatureAvailable('roleCurrentPermissions') && (
                <p className="mb-3 flex items-center gap-2 text-xs text-gray-500">
                    <ComingSoonBadge feature="roleCurrentPermissions" />
                    Saving replaces this role&apos;s whole permission set.
                </p>
            )}

            <div className="max-h-[55vh] overflow-auto pr-2">
                <div className="flex flex-col gap-5">
                    {grouped.map(([group, names]) => (
                        <div key={group}>
                            <div className="text-sm font-semibold mb-2">
                                {group}
                            </div>
                            <div className="grid grid-cols-1 md:grid-cols-2 gap-2">
                                {names.map((name) => (
                                    <Checkbox
                                        key={name}
                                        checked={selected.includes(name)}
                                        onChange={() => toggle(name)}
                                    >
                                        <code className="text-xs bg-gray-100 dark:bg-gray-700 px-1.5 py-0.5 rounded font-mono">
                                            {name}
                                        </code>
                                    </Checkbox>
                                ))}
                            </div>
                        </div>
                    ))}
                </div>
            </div>

            <div className="flex justify-end gap-2 mt-6">
                <Button
                    variant="default"
                    onClick={onClose}
                    disabled={submitting}
                >
                    Cancel
                </Button>
                <Button
                    variant="solid"
                    onClick={handleSubmit}
                    loading={submitting}
                >
                    Save
                </Button>
            </div>
        </Dialog>
    )
}

export default AssignPermissionsModal
