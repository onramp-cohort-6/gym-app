import { useState } from 'react'
import { useLocation, useNavigate } from 'react-router'
import Alert from '@/kit/ui/Alert'
import Button from '@/kit/ui/Button'
import Loading from '@/kit/shared/Loading'
import ActionLink from '@/kit/shared/ActionLink'
import useTimeOutMessage from '@/kit/hooks/useTimeOutMessage'
import useAppSettings from '@/hooks/useAppSettings'
import ResetPasswordForm from './components/ResetPasswordForm'

type ResetPasswordProps = {
    signInUrl?: string
    forgotUrl?: string
}

/**
 * Step 2 of the emailed-code password reset (S10): identifier, the 6-digit code and a new password.
 * The identifier arrives from the previous screen through router state (never the URL) and can be typed.
 */
export const ResetPasswordBase = ({
    signInUrl = '/sign-in',
    forgotUrl = '/forgot-password',
}: ResetPasswordProps) => {
    const [resetComplete, setResetComplete] = useState(false)
    const [message, setMessage] = useTimeOutMessage()
    const { isLoading, passwordResetByEmail } = useAppSettings()
    const navigate = useNavigate()
    const location = useLocation()
    const initialIdentifier =
        (location.state as { identifier?: string | null } | null)
            ?.identifier ?? ''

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
                <h3 className="mb-2">Reset password</h3>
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
                {resetComplete ? (
                    <>
                        <h3 className="mb-1">Password changed</h3>
                        <p className="font-semibold heading-text">
                            Your password was reset and you were signed out
                            everywhere. Sign in with the new password.
                        </p>
                    </>
                ) : (
                    <>
                        <h3 className="mb-1">Set a new password</h3>
                        <p className="font-semibold heading-text">
                            Enter the 6-digit code we emailed you and choose a
                            new password.
                        </p>
                    </>
                )}
            </div>
            {message && (
                <Alert showIcon className="mb-4" type="danger">
                    <span className="break-all">{message}</span>
                </Alert>
            )}
            <ResetPasswordForm
                resetComplete={resetComplete}
                initialIdentifier={initialIdentifier}
                setMessage={setMessage}
                setResetComplete={setResetComplete}
            >
                <Button
                    block
                    variant="solid"
                    type="button"
                    onClick={() => navigate(signInUrl)}
                >
                    Go to sign in
                </Button>
            </ResetPasswordForm>
            {!resetComplete && (
                <div className="mt-4 text-center">
                    <ActionLink
                        to={forgotUrl}
                        className="heading-text font-bold"
                        themeColor={false}
                    >
                        Send me a new code
                    </ActionLink>
                </div>
            )}
            {backToSignIn}
        </div>
    )
}

const ResetPassword = () => {
    return <ResetPasswordBase />
}

export default ResetPassword
