import { useEffect, useState } from 'react'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Select from '@/kit/ui/Select'
import { FormItem, Form } from '@/kit/ui/Form'
import { workspaceLabel } from '@/utils/workspaceLabel'
import type { InviteUserSectionProps } from '../interfaces'

const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

/**
 * Invite by email: email, workspace (labelled with its owner) and role. The workspace's assignable roles
 * load through `onWorkspaceChange`. Presentational: the submit and the policy live in the page hook.
 */
const InviteUserSection = ({
    workspaces,
    roles,
    canInviteByEmail,
    isInviting,
    onWorkspaceChange,
    onSubmit,
}: InviteUserSectionProps) => {
    const [email, setEmail] = useState('')
    const [workspaceId, setWorkspaceId] = useState('')
    const [roleId, setRoleId] = useState('')
    const [touched, setTouched] = useState(false)

    useEffect(() => {
        onWorkspaceChange(workspaceId)
    }, [workspaceId, onWorkspaceChange])

    const workspaceOptions = workspaces.map((w) => ({
        value: w.id,
        label: workspaceLabel(w),
    }))
    const roleOptions = roles.map((r) => ({ value: r.id, label: r.name }))

    const emailValid = EMAIL_PATTERN.test(email.trim())
    const complete = emailValid && !!workspaceId && !!roleId

    return (
        <AdaptiveCard>
            <div className="flex flex-col gap-6 p-2">
                <div>
                    <h5 className="mb-1">Invite by email</h5>
                    <p className="text-sm text-gray-500">
                        An existing account is added to the workspace right
                        away; a new address gets an email with a link to set
                        their own password.
                    </p>
                </div>

                {!canInviteByEmail && (
                    <div className="rounded-lg border border-amber-300 px-4 py-3 text-sm">
                        Inviting needs the email service, which is not active
                        yet. Ask a platform admin to configure it on the
                        Integrations page.
                    </div>
                )}

                <Form
                    onSubmit={(e) => {
                        e.preventDefault()
                        setTouched(true)
                        if (complete && canInviteByEmail) {
                            void onSubmit({
                                email: email.trim(),
                                workspaceId,
                                roleId,
                            })
                        }
                    }}
                >
                    <div className="flex flex-col gap-5">
                        <FormItem
                            label="Email"
                            invalid={touched && !emailValid}
                            errorMessage="Enter a valid email address"
                        >
                            <Input
                                type="email"
                                placeholder="teammate@example.com"
                                value={email}
                                disabled={!canInviteByEmail}
                                onChange={(e) => setEmail(e.target.value)}
                            />
                        </FormItem>
                        <FormItem
                            label="Workspace"
                            invalid={touched && !workspaceId}
                            errorMessage="Select a workspace"
                        >
                            <Select
                                options={workspaceOptions}
                                value={
                                    workspaceOptions.find(
                                        (o) => o.value === workspaceId,
                                    ) ?? null
                                }
                                placeholder="Select workspace"
                                isDisabled={!canInviteByEmail}
                                onChange={(opt) => {
                                    setWorkspaceId(opt?.value ?? '')
                                    setRoleId('')
                                }}
                            />
                        </FormItem>
                        <FormItem
                            label="Role"
                            invalid={touched && !roleId}
                            errorMessage="Select a role"
                        >
                            <Select
                                options={roleOptions}
                                value={
                                    roleOptions.find(
                                        (o) => o.value === roleId,
                                    ) ?? null
                                }
                                placeholder={
                                    workspaceId
                                        ? 'Select role'
                                        : 'Select a workspace first'
                                }
                                isDisabled={!workspaceId || !canInviteByEmail}
                                onChange={(opt) => setRoleId(opt?.value ?? '')}
                            />
                        </FormItem>
                        <div className="flex justify-end">
                            <Button
                                variant="solid"
                                type="submit"
                                loading={isInviting}
                                disabled={!canInviteByEmail}
                            >
                                Send invite
                            </Button>
                        </div>
                    </div>
                </Form>
            </div>
        </AdaptiveCard>
    )
}

export default InviteUserSection
