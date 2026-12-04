import { useState, useEffect, useCallback, useRef } from 'react'
import { useParams, useNavigate } from 'react-router'
import {
    apiGetUserById,
    apiUpdateUser,
    apiDeleteUser,
    apiResetUserPassword,
} from '@/infrastructure/api/userApi'
import {
    apiGetUserWorkspaces,
    apiGetWorkspaceAssignableRoles,
} from '@/infrastructure/api/workspaceApi'
import { ApiError, UnprocessableEntityError } from '@/core'
import { USERNAME_ERROR_CODE_PREFIX } from '@/utils/usernameRules'
import { PASSWORD_MIN_LENGTH } from '@/configs/passwordPolicy'
import toast from '@/kit/ui/toast'
import Notification from '@/kit/ui/Notification'
import { showUserFormError } from '@/features/users/form/userFormErrors'
import type { IUser } from '@/domain/interfaces/IUser'
import type {
    WorkspaceMembership,
    WorkspaceRole,
} from '@/infrastructure/api/workspaceApi'
import type { UserEditFormValues } from '@/features/users/form/UserForm'
import type { UserEditState } from '../interfaces'

export default function useUserEdit(): UserEditState {
    const { id } = useParams<{ id: string }>()
    const navigate = useNavigate()

    const [user, setUser] = useState<IUser | null>(null)
    // Roles are workspace-scoped — fetched for whichever workspace the form
    // selects (see onWorkspaceChange).
    const [roles, setRoles] = useState<WorkspaceRole[]>([])
    // The workspace select means "which of this user's memberships to edit
    // the role in" — only their actual memberships are valid choices. Keep
    // the membership rows (each carries that workspace's current roleId).
    const [memberships, setMemberships] = useState<WorkspaceMembership[]>([])
    const [loading, setLoading] = useState(true)
    const [isSubmitting, setIsSubmitting] = useState(false)
    // The backend's Username.* failure (taken/invalid/reserved) rendered
    // under the Username field by BasicInfoSection.
    const [usernameError, setUsernameError] = useState<string | null>(null)
    const [isChangingPassword, setIsChangingPassword] = useState(false)
    const [newPassword, setNewPassword] = useState('')
    const [confirmPassword, setConfirmPassword] = useState('')
    const [passwordError, setPasswordError] = useState('')
    const [deleteDialogOpen, setDeleteDialogOpen] = useState(false)

    useEffect(() => {
        if (!id) return
        setLoading(true)
        Promise.all([apiGetUserById(id), apiGetUserWorkspaces(id)])
            .then(([userRes, workspacesRes]) => {
                if (userRes.data) setUser(userRes.data)
                setMemberships(workspacesRes.data ?? [])
            })
            .catch((err) => console.error('[UserEdit] load error:', err))
            .finally(() => setLoading(false))
    }, [id])

    // Only the latest workspace's response may land — switching quickly must
    // not let a slower, older request overwrite the current role list.
    const latestRolesRequest = useRef(0)
    const onWorkspaceChange = useCallback((workspaceId: string) => {
        const requestId = ++latestRolesRequest.current
        if (!workspaceId) {
            setRoles([])
            return
        }
        apiGetWorkspaceAssignableRoles(workspaceId)
            .then((res) => {
                if (requestId === latestRolesRequest.current)
                    setRoles(res.data ?? [])
            })
            .catch(() => {
                if (requestId === latestRolesRequest.current) setRoles([])
            })
    }, [])

    const getDefaultValues = (): Partial<UserEditFormValues> => {
        if (!user) return {}
        return {
            displayName: user.displayName ?? '',
            username: user.username ?? '',
            phoneNumber: user.phoneNumber ?? '',
            dateOfBirth: user.dateOfBirth ?? '',
            roleId: user.roleId,
            workspaceId: user.workspaceId ?? '',
            avatarUrl: user.avatarUrl ?? '',
            isActive: user.isActive ?? true,
            facebook: user.facebook ?? '',
            twitter: user.twitter ?? '',
            linkedIn: user.linkedIn ?? '',
            pinterest: user.pinterest ?? '',
            addresses: user.addresses ?? [],
        }
    }

    const onFormSubmit = async (values: UserEditFormValues) => {
        if (!id || !user) return
        setIsSubmitting(true)
        setUsernameError(null)
        try {
            // roleId + workspace travel as a pair: any PUT carrying them is a
            // role change in that membership, so only send them when the role
            // actually differs from that membership's current one — a
            // name-only edit (or a workspace round-trip that lands back on the
            // same role) sends neither. Compare against the selected
            // membership's roleId, not GET /users/{id}'s.
            const membership = memberships.find(
                (m) => m.workspaceId === values.workspaceId,
            )
            const membershipChange =
                values.roleId !== '' &&
                !!membership &&
                values.roleId !== membership.roleId
            await apiUpdateUser(id, {
                displayName: values.displayName,
                username: values.username || null,
                phoneNumber: values.phoneNumber || null,
                dateOfBirth: values.dateOfBirth || null,
                ...(membershipChange
                    ? { roleId: values.roleId, workspaceId: values.workspaceId }
                    : {}),
                avatarUrl: values.avatarUrl,
                isActive: values.isActive,
                facebook: values.facebook || null,
                twitter: values.twitter || null,
                linkedIn: values.linkedIn || null,
                pinterest: values.pinterest || null,
                addresses: values.addresses ?? [],
            })
            toast.push(<Notification title="User updated" type="success" />, {
                placement: 'top-center',
            })
            navigate(`/users/${id}`)
        } catch (error) {
            const codeMessages = {
                'Workspace.SoleAdmin':
                    "This is the workspace's only admin — promote someone else first",
                'Users.NotAMember':
                    "This user isn't a member of that workspace",
                'Users.PlatformAdminOnly':
                    'Only a platform admin can edit users',
            }
            // Username.Taken (409) / Username.Invalid|Reserved (422) pin to
            // the field — backend message as is, suggestions included.
            const usernameCodeMessage =
                error instanceof ApiError &&
                error.code?.startsWith(USERNAME_ERROR_CODE_PREFIX)
                    ? error.message
                    : null
            if (usernameCodeMessage) setUsernameError(usernameCodeMessage)
            if (error instanceof UnprocessableEntityError && error.errors) {
                const entries = Object.entries(error.errors)
                const usernameMessages = entries.find(
                    ([field]) => field.toLowerCase() === 'username',
                )?.[1]
                const otherErrors = Object.fromEntries(
                    entries.filter(
                        ([field]) => field.toLowerCase() !== 'username',
                    ),
                )
                if (!usernameCodeMessage && usernameMessages?.length) {
                    setUsernameError(usernameMessages.join(' '))
                }
                if (Object.keys(otherErrors).length > 0) {
                    showUserFormError(
                        new UnprocessableEntityError(
                            error.message,
                            otherErrors,
                            error.code,
                        ),
                        codeMessages,
                        'Unable to update user',
                    )
                } else if (!usernameMessages?.length && !usernameCodeMessage) {
                    showUserFormError(
                        error,
                        codeMessages,
                        'Unable to update user',
                    )
                }
            } else if (!usernameCodeMessage) {
                showUserFormError(error, codeMessages, 'Unable to update user')
            }
        } finally {
            setIsSubmitting(false)
        }
    }

    const onConfirmDelete = async () => {
        if (!id) return
        await apiDeleteUser(id)
        setDeleteDialogOpen(false)
        toast.push(<Notification title="User deleted" type="success" />, {
            placement: 'top-center',
        })
        navigate('/users')
    }

    const onCancelDelete = () => setDeleteDialogOpen(false)

    const onChangePassword = async () => {
        if (!id) return
        if (newPassword.length < PASSWORD_MIN_LENGTH) {
            setPasswordError(
                `Password must be at least ${PASSWORD_MIN_LENGTH} characters`,
            )
            return
        }
        if (newPassword !== confirmPassword) {
            setPasswordError('Passwords do not match')
            return
        }
        setPasswordError('')
        setIsChangingPassword(true)
        try {
            await apiResetUserPassword(id, { newPassword })
            toast.push(
                <Notification title="Password updated" type="success" />,
                { placement: 'top-center' },
            )
            setNewPassword('')
            setConfirmPassword('')
        } finally {
            setIsChangingPassword(false)
        }
    }

    return {
        user,
        roles,
        memberships,
        loading,
        isSubmitting,
        usernameError,
        isChangingPassword,
        newPassword,
        confirmPassword,
        passwordError,
        setNewPassword,
        setConfirmPassword,
        deleteDialogOpen,
        setDeleteDialogOpen,
        getDefaultValues,
        onWorkspaceChange,
        onFormSubmit,
        onConfirmDelete,
        onCancelDelete,
        onChangePassword,
    }
}
