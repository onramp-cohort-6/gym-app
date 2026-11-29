import { useState } from 'react'
import { Navigate } from 'react-router'
import Logo from '@/kit/template/Logo'
import Alert from '@/kit/ui/Alert'
import Loading from '@/kit/shared/Loading'
import ActionLink from '@/kit/shared/ActionLink'
import useTimeOutMessage from '@/kit/hooks/useTimeOutMessage'
import { useThemeStore } from '@/store/themeStore'
import { useAuth } from '@/auth'
import { useMePolicy } from '@/hooks/useMePolicy'
import VerifyEmailCodeForm from './components/VerifyEmailCodeForm'
import CorrectEmailForm from './components/CorrectEmailForm'

/**
 * S9 verification screen. Shown (by ProtectedRoute) while the policy says the signed-in user must verify
 * their email; every other API call is refused until then, so this is the only place they can go. The
 * policy is the truth: once it stops saying `mustVerifyEmail` the user is sent into the app.
 */
export const VerifyEmailBase = () => {
    const [message, setMessage] = useTimeOutMessage()
    const [correcting, setCorrecting] = useState(false)
    const [sentTo, setSentTo] = useState<string | null>(null)

    const mode = useThemeStore((state) => state.mode)
    const { authenticated, user, signOut } = useAuth()
    const { isReady, mustVerifyEmail, refresh } = useMePolicy()

    if (!authenticated) {
        return <Navigate replace to="/sign-in" />
    }

    // The two older forced-change gates come first and have their own screens.
    if (user.mustChangeCredentials) {
        return <Navigate replace to="/force-change-credentials" />
    }
    if (user.mustChangePassword) {
        return <Navigate replace to="/force-change-password" />
    }

    if (!isReady) {
        return (
            <div className="flex flex-auto flex-col h-[40vh]">
                <Loading loading={true} />
            </div>
        )
    }

    // Verified already (or the gate is off) — nothing to do here.
    if (!mustVerifyEmail) {
        return <Navigate replace to="/" />
    }

    const shownEmail = sentTo ?? user.email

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
            <div className="mb-8">
                <h2 className="mb-2">Verify your email</h2>
                <p className="font-semibold heading-text">
                    {shownEmail
                        ? `We sent a 6-digit code to ${shownEmail}. Enter it to continue.`
                        : 'We sent you a 6-digit code. Enter it to continue.'}
                </p>
            </div>
            {message && (
                <Alert showIcon className="mb-4" type="danger">
                    <span className="break-all">{message}</span>
                </Alert>
            )}
            {correcting ? (
                <CorrectEmailForm
                    setMessage={setMessage}
                    onDone={(email) => {
                        setSentTo(email)
                        setCorrecting(false)
                    }}
                    onCancel={() => setCorrecting(false)}
                />
            ) : (
                <VerifyEmailCodeForm
                    setMessage={setMessage}
                    onVerified={() => void refresh()}
                    onCorrect={() => setCorrecting(true)}
                />
            )}
            <div className="mt-6 text-center">
                <ActionLink
                    to="/sign-in"
                    className="heading-text font-bold"
                    themeColor={false}
                    onClick={(e) => {
                        e.preventDefault()
                        signOut()
                    }}
                >
                    Sign out
                </ActionLink>
            </div>
        </>
    )
}

const VerifyEmail = () => {
    return <VerifyEmailBase />
}

export default VerifyEmail
