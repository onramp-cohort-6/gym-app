import { useState } from 'react'
import { useNavigate } from 'react-router'
import Alert from '@/kit/ui/Alert'
import Button from '@/kit/ui/Button'
import Loading from '@/kit/shared/Loading'
import ActionLink from '@/kit/shared/ActionLink'
import useTimeOutMessage from '@/kit/hooks/useTimeOutMessage'
import useAppSettings from '@/hooks/useAppSettings'
import ForgotPasswordForm from './components/ForgotPasswordForm'

type ForgotPasswordProps = {
    signInUrl?: string
    resetUrl?: string
}

/**
 * Step 1 of the emailed-code password reset (S10). The page only works while the public settings say
 * `passwordResetByEmail` (the email service is active); otherwise it explains that and offers sign-in.
 * The confirmation is always the same neutral sentence, whether or not the account exists.
 */
export const ForgotPasswordBase = ({
    signInUrl = '/sign-in',
    resetUrl = '/reset-password',
}: ForgotPasswordProps) => {
    const [requestedFor, setRequestedFor] = useState<string | null>(null)
    const [message, setMessage] = useTimeOutMessage()
    const { isLoading, passwordResetByEmail } = useAppSettings()
    const navigate = useNavigate()

    const backToSignIn = (
        <div className="mt-4 text-center">
            <span>Back to </span>
            <ActionLink
                to={signInUrl}
                className="heading-text font-bold"
                themeColor={false}
            >
                Sign in
            </ActionLink>
        </div>
    )

    if (isLoading) {
        return (
            <div className="flex flex-auto flex-col h-[30vh]">
                <Loading loading={true} />
            </div>
        )
    }

    if (!passwordResetByEmail) {
        return (
            <div>
                <h3 className="mb-2">Forgot password</h3>
                <Alert showIcon className="mb-4" type="info">
                    Password reset by email is not available right now. Contact
                    your administrator if you cannot sign in.
                </Alert>
                {backToSignIn}
            </div>
        )
    }

    return (
        <div>
            <div className="mb-6">
                {requestedFor ? (
                    <>
                        <h3 className="mb-2">Check your email</h3>
                        <p className="font-semibold heading-text">
                            If an account exists for that address or username,
                            we sent a 6-digit code to its email. It expires in
                            15 minutes.
                        </p>
                    </>
                ) : (
                    <>
                        <h3 className="mb-2">Forgot password</h3>
                        <p className="font-semibold heading-text">
                            Enter your email or username and we will email you a
                            code to choose a new password.
                        </p>
                    </>
                )}
            </div>
            {message && (
                <Alert showIcon className="mb-4" type="danger">
                    <span className="break-all">{message}</span>
                </Alert>
            )}
            <ForgotPasswordForm
                requested={requestedFor !== null}
                setMessage={setMessage}
                onRequested={setRequestedFor}
            >
                <Button
                    block
                    variant="solid"
                    type="button"
                    onClick={() =>
                        navigate(resetUrl, {
                            state: { identifier: requestedFor },
                        })
                    }
                >
                    I have a code
                </Button>
            </ForgotPasswordForm>
            {backToSignIn}
        </div>
    )
}

const ForgotPassword = () => {
    return <ForgotPasswordBase />
}

export default ForgotPassword
