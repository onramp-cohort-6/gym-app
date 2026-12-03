import { useEffect } from 'react'
import { useFormContext, useWatch, Controller } from 'react-hook-form'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import Select from '@/kit/ui/Select'
import { FormItem } from '@/kit/ui/Form'
import type {
    WorkspaceMembership,
    WorkspaceRole,
} from '@/infrastructure/api/workspaceApi'
import type { UserEditFormValues } from '../UserForm'

type Props = {
    roles: WorkspaceRole[]
    memberships: WorkspaceMembership[]
    onWorkspaceChange: (workspaceId: string) => void
}

const RoleWorkspaceSection = ({
    roles,
    memberships,
    onWorkspaceChange,
}: Props) => {
    const {
        control,
        setValue,
        formState: { errors },
    } = useFormContext<UserEditFormValues>()

    const workspaceId = useWatch({ control, name: 'workspaceId' })

    // Roles are assignable only within a workspace — ask the hook to load
    // them whenever the selection changes ('' clears the list). Fires on
    // mount too, so an existing user's workspace loads its roles up front.
    useEffect(() => {
        onWorkspaceChange(workspaceId ?? '')
    }, [workspaceId, onWorkspaceChange])

    const roleOptions = roles.map((r) => ({ value: r.id, label: r.name }))
    // Only the workspaces this user actually belongs to — the select picks
    // which membership's role to change, not a free-standing assignment.
    const workspaceOptions = memberships.map((m) => ({
        value: m.workspaceId,
        label: m.workspaceName,
    }))

    return (
        <AdaptiveCard>
            <h5 className="mb-4">Role & Access</h5>
            <div className="flex flex-col gap-4">
                <FormItem
                    label="Role"
                    invalid={!!errors.roleId}
                    errorMessage={errors.roleId?.message}
                >
                    <Controller
                        name="roleId"
                        control={control}
                        render={({ field }) => (
                            <Select
                                options={roleOptions}
                                value={
                                    roleOptions.find(
                                        (o) => o.value === field.value,
                                    ) ?? null
                                }
                                placeholder={
                                    workspaceId
                                        ? 'Select role'
                                        : 'Select a workspace first'
                                }
                                isDisabled={!workspaceId}
                                onChange={(opt) =>
                                    field.onChange(opt?.value ?? '')
                                }
                            />
                        )}
                    />
                </FormItem>
                <FormItem label="Workspace (role applies here)">
                    <Controller
                        name="workspaceId"
                        control={control}
                        render={({ field }) => (
                            <Select
                                options={workspaceOptions}
                                value={
                                    workspaceOptions.find(
                                        (o) => o.value === field.value,
                                    ) ?? null
                                }
                                placeholder="Select a workspace"
                                onChange={(opt) => {
                                    field.onChange(opt?.value ?? '')
                                    // Seed the role with the user's current
                                    // role in the newly selected workspace —
                                    // blank only when it has no membership
                                    // there (shouldn't happen: the options
                                    // come from memberships).
                                    const membership = memberships.find(
                                        (m) => m.workspaceId === opt?.value,
                                    )
                                    setValue('roleId', membership?.roleId ?? '')
                                }}
                            />
                        )}
                    />
                </FormItem>
            </div>
        </AdaptiveCard>
    )
}

export default RoleWorkspaceSection
