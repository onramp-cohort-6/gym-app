import { useForm, FormProvider } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import StickyFooter from '@/kit/shared/StickyFooter'
import CreateInfoSection from './sections/CreateInfoSection'
import CreateRoleWorkspaceSection from './sections/CreateRoleWorkspaceSection'
import CreateAvatarSection from './sections/CreateAvatarSection'
import { optionalUsernameSchema } from '@/utils/usernameRules'
import type { WorkspaceRole } from '@/infrastructure/api/workspaceApi'
import type { IWorkspace } from '@/domain/interfaces/IWorkspace'
import type { ReactNode } from 'react'
import { PASSWORD_MIN_LENGTH } from '@/configs/passwordPolicy'

const userCreateSchema = z.object({
    email: z.string().email('Valid email required'),
    password: z
        .string()
        .min(
            PASSWORD_MIN_LENGTH,
            `Password must be at least ${PASSWORD_MIN_LENGTH} characters`,
        ),
    displayName: z.string().optional(),
    username: optionalUsernameSchema,
    roleId: z.string().min(1, 'Role required'),
    // POST /users requires the membership's workspace (422 Validation.Failed on WorkspaceId).
    workspaceId: z.string().min(1, 'Select a workspace'),
    avatarUrl: z.string().optional(),
})

export type UserCreateFormValues = z.infer<typeof userCreateSchema>

export type UserCreateFormProps = {
    roles: WorkspaceRole[]
    workspaces: IWorkspace[]
    passwordRuleErrors?: string[]
    /** The backend's `Username.*` failure (taken/invalid/reserved) shown under the field. */
    usernameError?: string | null
    defaultValues?: Partial<UserCreateFormValues>
    onWorkspaceChange: (workspaceId: string) => void
    onFormSubmit: (values: UserCreateFormValues) => void
    children?: ReactNode
}

const UserCreateForm = ({
    roles,
    workspaces,
    passwordRuleErrors,
    usernameError,
    defaultValues,
    onWorkspaceChange,
    onFormSubmit,
    children,
}: UserCreateFormProps) => {
    const methods = useForm<UserCreateFormValues>({
        resolver: zodResolver(userCreateSchema),
        defaultValues: {
            email: '',
            password: '',
            displayName: '',
            roleId: '',
            workspaceId: '',
            avatarUrl: '',
            ...defaultValues,
        },
    })

    return (
        <FormProvider {...methods}>
            <form onSubmit={methods.handleSubmit(onFormSubmit)}>
                <div className="flex flex-col lg:flex-row gap-6">
                    <div className="flex-1 flex flex-col gap-6">
                        <CreateInfoSection
                            passwordRuleErrors={passwordRuleErrors}
                            usernameError={usernameError}
                        />
                        <CreateRoleWorkspaceSection
                            roles={roles}
                            workspaces={workspaces}
                            onWorkspaceChange={onWorkspaceChange}
                        />
                    </div>
                    <div className="lg:w-64 flex flex-col gap-6">
                        <CreateAvatarSection />
                    </div>
                </div>
                <StickyFooter
                    className="py-3"
                    stickyClass="border-t border-gray-200 dark:border-gray-700 bg-white dark:bg-gray-800"
                >
                    {children}
                </StickyFooter>
            </form>
        </FormProvider>
    )
}

export default UserCreateForm
