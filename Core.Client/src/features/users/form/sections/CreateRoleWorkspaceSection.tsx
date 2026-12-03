import { useEffect } from 'react'
import { workspaceLabel } from '@/utils/workspaceLabel'
import { useFormContext, useWatch, Controller } from 'react-hook-form'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import Select from '@/kit/ui/Select'
import { FormItem } from '@/kit/ui/Form'
import type { WorkspaceRole } from '@/infrastructure/api/workspaceApi'
import type { IWorkspace } from '@/domain/interfaces/IWorkspace'
import type { UserCreateFormValues } from '../UserCreateForm'

type Props = {
    roles: WorkspaceRole[]
    workspaces: IWorkspace[]
    onWorkspaceChange: (workspaceId: string) => void
}

const CreateRoleWorkspaceSection = ({
    roles,
    workspaces,
    onWorkspaceChange,
}: Props) => {
    const {
        control,
        setValue,
        formState: { errors },
    } = useFormContext<UserCreateFormValues>()

    const workspaceId = useWatch({ control, name: 'workspaceId' })

    // Roles are assignable only within a workspace — ask the hook to load
    // them whenever the selection changes ('' clears the list).
    useEffect(() => {
        onWorkspaceChange(workspaceId ?? '')
    }, [workspaceId, onWorkspaceChange])

    const roleOptions = roles.map((r) => ({ value: r.id, label: r.name }))
    // Workspace is required — a new user is created as a member of one.
    const workspaceOptions = workspaces.map((w) => ({
        value: w.id,
        label: workspaceLabel(w),
    }))

    return (
        <AdaptiveCard>
            <h5 className="mb-5">Role & Access</h5>
            <div className="flex flex-col gap-5">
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
                <FormItem
                    label="Workspace"
                    invalid={!!errors.workspaceId}
                    errorMessage={errors.workspaceId?.message}
                >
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
                                    setValue('roleId', '')
                                }}
                            />
                        )}
                    />
                </FormItem>
            </div>
        </AdaptiveCard>
    )
}

export default CreateRoleWorkspaceSection
