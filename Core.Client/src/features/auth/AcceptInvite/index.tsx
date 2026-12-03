import { useEffect, useState } from 'react'
import { useParams, Link } from 'react-router'
import Logo from '@/kit/template/Logo'
import Alert from '@/kit/ui/Alert'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import PasswordInput from '@/kit/shared/PasswordInput'
import PasswordRuleErrors from '@/kit/shared/PasswordRuleErrors'
import Spinner from '@/kit/ui/Spinner'
import { FormItem, Form } from '@/kit/ui/Form'
import { showApiErrorToast as showErrorToast } from '@/utils/apiErrorToast'
import { useThemeStore } from '@/store/themeStore'
import {
    apiGetWorkspaceInvite,
    apiAcceptWorkspaceInvite,
} from '@/infrastructure/api/workspaceApi'
import type { WorkspaceInvitePreview } from '@/infrastructure/api/workspaceApi'
import { ApiError, UnprocessableEntityError } from '@/core'

/**
 * Public accept-invite page — "either to register, or to be added". If the email already had
 * an account by the time this link is clicked, the backend just attaches the membership and no
 * name/password is needed; otherwise this form creates the account too.
 */
const AcceptInvite = () => {
    const { token } = useParams<{ token: string }>()
    const mode = useThemeStore((state) => state.mode)

    const [preview, setPreview] = useState<WorkspaceInvitePreview | null>(null)
    const [loadError, setLoadError] = useState<string | null>(null)
    const [isLoading, setIsLoading] = useState(true)

    const [firstName, setFirstName] = useState('')
    const [lastName, setLastName] = useState('')
    const [password, setPassword] = useState('')
    // One 422 entry per broken password rule — kept as a list so the field
    // can show them all, not just the first.
    const [passwordRuleErrors, setPasswordRuleErrors] = useState<string[]>([])
    const [isSubmitting, setIsSubmitting] = useState(false)
    const [isAccepted, setIsAccepted] = useState(false)

    useEffect(() => {
        if (!token) return
        apiGetWorkspaceInvite(token)
            .then((res) => {
                if (res.data) setPreview(res.data)
                else setLoadError('This invite link is invalid or has expired.')
            })
            .catch((error) => {
                setLoadError(
                    error instanceof ApiError
                        ? error.message
                        : 'This invite link is invalid or has expired.',
                )
            })
            .finally(() => setIsLoading(false))
    }, [token])

    const handleSubmit = async () => {
        if (!token) return
        setIsSubmitting(true)
        setPasswordRuleErrors([])
        try {
            await apiAcceptWorkspaceInvite(token, {
                firstName,
                lastName,
                password,
            })
            setIsAccepted(true)
        } catch (error) {
            if (error instanceof UnprocessableEntityError && error.errors) {
                // Password rule entries render as a list under the field;
                // other field errors still go through the toast.
                const entries = Object.entries(error.errors)
                const passwordMessages = entries.find(
                    ([field]) => field.toLowerCase() === 'password',
                )?.[1]
                const otherErrors = Object.fromEntries(
                    entries.filter(
                        ([field]) => field.toLowerCase() !== 'password',
                    ),
                )
                if (passwordMessages?.length) {
                    setPasswordRuleErrors(passwordMessages)
                }
                if (Object.keys(otherErrors).length > 0) {
                    showErrorToast(
                        new UnprocessableEntityError(
                            error.message,
                            otherErrors,
                            error.code,
                        ),
                        'Unable to accept this invite',
                    )
                } else if (!passwordMessages?.length) {
                    showErrorToast(error, 'Unable to accept this invite')
                }
            } else {
                showErrorToast(error, 'Unable to accept this invite')
            }
        } finally {
            setIsSubmitting(false)
        }
    }

    return (
        <>
            <div className="mb-8">
                <Logo
                    type="streamline"
                    mode={mode}
                    imgClass="mx-auto"
                    logoWidth={60}
                />
            </div>

            {isLoading ? (
                <div className="flex justify-center py-12">
                    <Spinner size={32} />
                </div>
            ) : loadError ? (
                <>
                    <Alert showIcon className="mb-4" type="danger">
                        {loadError}
                    </Alert>
                    <div className="text-center">
                        <Link to="/sign-in" className="heading-text font-bold">
                            Back to sign in
                        </Link>
                    </div>
                </>
            ) : isAccepted ? (
                <>
                    <div className="mb-8 text-center">
                        <h3 className="mb-1">You&apos;re in!</h3>
                        <p className="font-semibold heading-text">
                            Your account is ready — sign in to get started.
                        </p>
                    </div>
                    <Link to="/sign-in">
                        <Button variant="solid" block>
                            Sign in
                        </Button>
                    </Link>
                </>
            ) : (
                <>
                    <div className="mb-8">
                        <h3 className="mb-1">You&apos;re invited</h3>
                        <p className="font-semibold heading-text">
                            Join <strong>{preview?.workspaceName}</strong> as{' '}
                            <strong>{preview?.roleName}</strong>
                        </p>
                    </div>
                    <Form
                        onSubmit={(e) => {
                            e.preventDefault()
                            void handleSubmit()
                        }}
                    >
                        <div className="flex flex-col gap-4">
                            <FormItem label="Email">
                                <Input value={preview?.email ?? ''} disabled />
                            </FormItem>
                            <FormItem label="First name">
                                <Input
                                    value={firstName}
                                    onChange={(e) =>
                                        setFirstName(e.target.value)
                                    }
                                />
                            </FormItem>
                            <FormItem label="Last name">
                                <Input
                                    value={lastName}
                                    onChange={(e) =>
                                        setLastName(e.target.value)
                                    }
                                />
                            </FormItem>
                            <FormItem label="Password">
                                <PasswordInput
                                    value={password}
                                    onChange={(e) =>
                                        setPassword(e.target.value)
                                    }
                                />
                                <PasswordRuleErrors
                                    messages={passwordRuleErrors}
                                />
                            </FormItem>
                        </div>
                        <Button
                            variant="solid"
                            type="submit"
                            block
                            className="mt-6"
                            loading={isSubmitting}
                            disabled={!password}
                        >
                            Accept invite
                        </Button>
                    </Form>
                </>
            )}
        </>
    )
}

export default AcceptInvite
