import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import Dialog from '@/kit/ui/Dialog'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Select from '@/kit/ui/Select'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { FormItem, Form } from '@/kit/ui/Form'
import { showFeatureAwareErrorToast as showErrorToast } from '@/utils/featureDisabled'
import { useMePolicy } from '@/hooks/useMePolicy'
import {
    apiAddWorkspaceMember,
    apiInviteWorkspaceMember,
    apiGetWorkspaceAssignableRoles,
} from '@/infrastructure/api/workspaceApi'
import type { WorkspaceRole } from '@/infrastructure/api/workspaceApi'

export interface AddMemberDialogProps {
    open: boolean
    workspaceId: string
    workspaceName: string
    onClose: () => void
    onAdded: () => void
}

/**
 * "Add or invite a member" — an existing account is attached to the workspace immediately; an
 * email with no account yet gets a real accept-invite email instead (Phase 20's
 * `InviteWorkspaceMemberCommand`, a strict superset of the old add-only-existing-accounts
 * behavior). One form covers both outcomes; the response says which one happened.
 *
 * Invite-by-email needs the email service: while the policy's `invites` capability is off (or not
 * known yet — fail closed) the dialog only adds an existing account through the add-member
 * endpoint, which has no email dependency, and says so.
 */
const AddMemberDialog = ({
    open,
    workspaceId,
    workspaceName,
    onClose,
    onAdded,
}: AddMemberDialogProps) => {
    const [email, setEmail] = useState('')
    const [roles, setRoles] = useState<WorkspaceRole[]>([])
    const [roleId, setRoleId] = useState<string | null>(null)
    const [submitting, setSubmitting] = useState(false)
    const { t } = useTranslation()
    const canInvite = useMePolicy().isFeatureAvailable('inviteByEmail')

    useEffect(() => {
        if (!open) return
        setEmail('')
        setRoleId(null)
        apiGetWorkspaceAssignableRoles(workspaceId)
            .then((res) => setRoles(res.data ?? []))
            .catch(() => undefined)
    }, [open, workspaceId])

    const roleOptions = roles.map((r) => ({ value: r.id, label: r.name }))

    const handleSubmit = async () => {
        if (!email || !roleId) return
        setSubmitting(true)
        try {
            if (!canInvite) {
                const added = await apiAddWorkspaceMember(
                    workspaceId,
                    email,
                    roleId,
                )
                if (added.data) {
                    toast.push(
                        <Notification
                            title={t('policy.members.added', {
                                email: added.data.userEmail,
                                workspace: workspaceName,
                            })}
                            type="success"
                        />,
                        { placement: 'top-center' },
                    )
                    onAdded()
                    onClose()
                }
                return
            }
            const res = await apiInviteWorkspaceMember(
                workspaceId,
                email,
                roleId,
            )
            if (res.data) {
                toast.push(
                    <Notification
                        title={
                            res.data.wasExistingAccount
                                ? `${res.data.email} added to ${workspaceName}`
                                : `Invite sent to ${res.data.email}`
                        }
                        type="success"
                    />,
                    { placement: 'top-center' },
                )
                onAdded()
                onClose()
            }
        } catch (error) {
            showErrorToast(
                error,
                canInvite
                    ? 'Unable to add or invite that person'
                    : t('policy.members.addFailed'),
            )
        } finally {
            setSubmitting(false)
        }
    }

    return (
        <Dialog isOpen={open} width={440} onClose={onClose}>
            <div className="flex items-center gap-2 mb-1">
                <h5 className="text-lg font-semibold">
                    {canInvite
                        ? 'Add or invite a member'
                        : t('policy.members.addTitle')}
                </h5>
            </div>
            <p className="text-sm text-gray-500 mb-4">
                For <strong>{workspaceName}</strong> —{' '}
                {canInvite
                    ? 'an existing account is added right away; a new email creates an invite and emails the accept link.'
                    : t('policy.members.addDescription')}
            </p>
            <Form
                onSubmit={(e) => {
                    e.preventDefault()
                    void handleSubmit()
                }}
            >
                <div className="flex flex-col gap-4">
                    <FormItem label="Email">
                        <Input
                            type="email"
                            placeholder="teammate@example.com"
                            value={email}
                            onChange={(e) => setEmail(e.target.value)}
                        />
                    </FormItem>
                    <FormItem label="Role">
                        <Select
                            options={roleOptions}
                            value={
                                roleOptions.find((o) => o.value === roleId) ??
                                null
                            }
                            onChange={(opt) =>
                                setRoleId(
                                    (opt as { value: string } | null)?.value ??
                                        null,
                                )
                            }
                        />
                    </FormItem>
                </div>
                <div className="flex justify-end gap-2 mt-6">
                    <Button
                        type="button"
                        variant="default"
                        disabled={submitting}
                        onClick={onClose}
                    >
                        Cancel
                    </Button>
                    <Button
                        variant="solid"
                        type="submit"
                        loading={submitting}
                        disabled={!email || !roleId}
                    >
                        {canInvite
                            ? 'Add or invite'
                            : t('policy.members.addAction')}
                    </Button>
                </div>
            </Form>
        </Dialog>
    )
}

export default AddMemberDialog
