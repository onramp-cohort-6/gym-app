import { useForm, FormProvider } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import StickyFooter from '@/kit/shared/StickyFooter'
import { optionalUsernameSchema } from '@/utils/usernameRules'
import BasicInfoSection from './sections/BasicInfoSection'
import RoleWorkspaceSection from './sections/RoleWorkspaceSection'
import AddressesSection from './sections/AddressesSection'
import SocialLinksSection from './sections/SocialLinksSection'
import AvatarSection from './sections/AvatarSection'
import AccountStatusSection from './sections/AccountStatusSection'
import type {
    WorkspaceMembership,
    WorkspaceRole,
} from '@/infrastructure/api/workspaceApi'
import type { ReactNode } from 'react'

const userEditSchema = z.object({
    displayName: z.string().min(1, 'Full name required'),
    username: optionalUsernameSchema,
    phoneNumber: z.string().optional(),
    dateOfBirth: z.string().optional(),
    roleId: z.string().min(1, 'Role required'),
    workspaceId: z.string(),
    avatarUrl: z.string().optional(),
    isActive: z.boolean().optional(),
    facebook: z.string().optional(),
    twitter: z.string().optional(),
    linkedIn: z.string().optional(),
    pinterest: z.string().optional(),
    addresses: z
        .array(
            z.object({
                id: z.string(),
                label: z.string().optional(),
                street: z.string().min(1, 'Street required'),
                floor: z.string().optional(),
                city: z.string().min(1, 'City required'),
                postalCode: z.string().optional(),
                country: z.string().min(1, 'Country required'),
            }),
        )
        .optional(),
})

export type UserEditFormValues = z.infer<typeof userEditSchema>

export type UserFormProps = {
    userId: string
    email: string
    roles: WorkspaceRole[]
    memberships: WorkspaceMembership[]
    /** The backend's `Username.*` failure (taken/invalid/reserved) shown under the field. */
    usernameError?: string | null
    defaultValues?: Partial<UserEditFormValues>
    onWorkspaceChange: (workspaceId: string) => void
    onFormSubmit: (values: UserEditFormValues) => void
    children?: ReactNode
    rightExtra?: ReactNode
}

const UserForm = ({
    userId,
    email,
    roles,
    memberships,
    usernameError,
    defaultValues,
    onWorkspaceChange,
    onFormSubmit,
    children,
    rightExtra,
}: UserFormProps) => {
    const methods = useForm<UserEditFormValues>({
        resolver: zodResolver(userEditSchema),
        defaultValues: {
            displayName: '',
            roleId: '',
            workspaceId: '',
            avatarUrl: '',
            isActive: true,
            ...defaultValues,
        },
    })

    return (
        <FormProvider {...methods}>
            <form onSubmit={methods.handleSubmit(onFormSubmit)}>
                <div className="flex flex-col lg:flex-row gap-4 p-4">
                    <div className="flex-1 flex flex-col gap-4">
                        <BasicInfoSection
                            email={email}
                            usernameError={usernameError}
                        />
                        <RoleWorkspaceSection
                            roles={roles}
                            memberships={memberships}
                            onWorkspaceChange={onWorkspaceChange}
                        />
                        <AddressesSection />
                    </div>
                    <div className="lg:w-96 flex flex-col gap-4">
                        <AvatarSection userId={userId} />
                        <AccountStatusSection />
                        <SocialLinksSection />
                        {rightExtra}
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

export default UserForm
