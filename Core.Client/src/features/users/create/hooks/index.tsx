import { useState, useEffect, useCallback, useRef } from 'react'
import { useNavigate } from 'react-router'
import { apiCreateUser } from '@/infrastructure/api/userApi'
import { useMePolicy } from '@/hooks/useMePolicy'
import { useSessionUser } from '@/store/authStore'
import { showFeatureAwareErrorToast } from '@/utils/featureDisabled'
import {
    apiGetWorkspaces,
    apiGetWorkspaceAssignableRoles,
    apiInviteWorkspaceMember,
} from '@/infrastructure/api/workspaceApi'
import { ApiError, UnprocessableEntityError } from '@/core'
import { USERNAME_ERROR_CODE_PREFIX } from '@/utils/usernameRules'
import toast from '@/kit/ui/toast'
import Notification from '@/kit/ui/Notification'
import { showUserFormError } from '@/features/users/form/userFormErrors'
import type { WorkspaceRole } from '@/infrastructure/api/workspaceApi'
import type { IWorkspace } from '@/domain/interfaces/IWorkspace'
import type { UserCreateFormValues } from '@/features/users/form/UserCreateForm'
import { FEATURE_KEYS } from '@/configs/featureKeys'
import type {
    AddMethod,
    InviteFormValues,
    UserCreateState,
} from '../interfaces'

export default function useUserCreate(): UserCreateState {
    const navigate = useNavigate()
    const { isReady, isFeatureAvailable, isFeatureEnabled } = useMePolicy()
    const authority = useSessionUser((state) => state.user.authority)
    // Adding people directly needs the usersForceAdd feature AND the permission; inviting needs the
    // inviteByEmail feature AND a working email service. The default method follows what the caller can do.
    const canForceAdd =
        isFeatureEnabled(FEATURE_KEYS.usersForceAdd) &&
        ((authority ?? []).includes('super_admin') ||
            (authority ?? []).includes('users.force-add'))
    const canInviteByEmail =
        isFeatureEnabled(FEATURE_KEYS.inviteByEmail) &&
        isFeatureAvailable('inviteByEmail')
    // Nothing renders until the policy is known.
    const defaultMethod: AddMethod | null = !isReady
        ? null
        : canForceAdd
          ? canInviteByEmail
              ? 'choice'
              : 'force'
          : 'invite'
    const [chosenMethod, setChosenMethod] = useState<AddMethod | null>(null)
    const method = chosenMethod ?? defaultMethod
    const canChangeMethod = canForceAdd && canInviteByEmail
    const [isInviting, setIsInviting] = useState(false)
    // Roles are workspace-scoped now — there is no global "pickable roles"
    // list; they're fetched for whichever workspace the form selects.
    const [roles, setRoles] = useState<WorkspaceRole[]>([])
    const [workspaces, setWorkspaces] = useState<IWorkspace[]>([])
    const [loading, setLoading] = useState(true)
    const [isSubmitting, setIsSubmitting] = useState(false)
    const [discardDialogOpen, setDiscardDialogOpen] = useState(false)
    // One 422 entry per broken password rule — rendered as a list under the
    // Password field by CreateInfoSection.
    const [passwordRuleErrors, setPasswordRuleErrors] = useState<string[]>([])
    // The backend's Username.* failure (taken/invalid/reserved) rendered
    // under the Username field — same pattern as passwordRuleErrors.
    const [usernameError, setUsernameError] = useState<string | null>(null)

    useEffect(() => {
        apiGetWorkspaces()
            .then((res) => setWorkspaces(res.data ?? []))
            .finally(() => setLoading(false))
    }, [])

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

    const onInviteSubmit = async (values: InviteFormValues) => {
        setIsInviting(true)
        try {
            const res = await apiInviteWorkspaceMember(
                values.workspaceId,
                values.email,
                values.roleId,
            )
            toast.push(
                <Notification
                    title={
                        res.data?.wasExistingAccount
                            ? `${values.email} was added`
                            : `Invite sent to ${values.email}`
                    }
                    type="success"
                />,
                { placement: 'top-center' },
            )
            navigate('/users')
        } catch (error) {
            // 409 Invites.TooSoon (cooldown) and the rest show the server message.
            showFeatureAwareErrorToast(error, 'Unable to invite that person')
        } finally {
            setIsInviting(false)
        }
    }

    const onFormSubmit = async (values: UserCreateFormValues) => {
        setIsSubmitting(true)
        setPasswordRuleErrors([])
        setUsernameError(null)
        try {
            await apiCreateUser({
                email: values.email,
                password: values.password,
                displayName: values.displayName,
                username: values.username || undefined,
                roleId: values.roleId,
                workspaceId: values.workspaceId || null,
                avatarUrl: values.avatarUrl || undefined,
            })
            toast.push(<Notification title="User created!" type="success" />, {
                placement: 'top-center',
            })
            navigate('/users')
        } catch (error) {
            const codeMessages = {
                'Users.PlatformAdminOnly':
                    'Only a platform admin can create users',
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
                // Password rule entries render as a list under the field;
                // username entries under their field; other field errors
                // still go through the toast.
                const entries = Object.entries(error.errors)
                const passwordMessages = entries.find(
                    ([field]) => field.toLowerCase() === 'password',
                )?.[1]
                const usernameMessages = entries.find(
                    ([field]) => field.toLowerCase() === 'username',
                )?.[1]
                const otherErrors = Object.fromEntries(
                    entries.filter(
                        ([field]) =>
                            field.toLowerCase() !== 'password' &&
                            field.toLowerCase() !== 'username',
                    ),
                )
                setPasswordRuleErrors(passwordMessages ?? [])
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
                        'Unable to create user',
                    )
                } else if (
                    !passwordMessages?.length &&
                    !usernameMessages?.length &&
                    !usernameCodeMessage
                ) {
                    showUserFormError(
                        error,
                        codeMessages,
                        'Unable to create user',
                    )
                }
            } else if (!usernameCodeMessage) {
                showUserFormError(error, codeMessages, 'Unable to create user')
            }
        } finally {
            setIsSubmitting(false)
        }
    }

    const onConfirmDiscard = () => {
        setDiscardDialogOpen(false)
        navigate('/users')
    }

    const onCancelDiscard = () => setDiscardDialogOpen(false)

    return {
        method,
        setMethod: setChosenMethod,
        canChangeMethod,
        canInviteByEmail,
        isInviting,
        onInviteSubmit,
        roles,
        workspaces,
        loading,
        isSubmitting,
        passwordRuleErrors,
        usernameError,
        discardDialogOpen,
        setDiscardDialogOpen,
        onWorkspaceChange,
        onFormSubmit,
        onConfirmDiscard,
        onCancelDiscard,
    }
}
