import Logo from '@/kit/template/Logo'
import Alert from '@/kit/ui/Alert'
import ForceChangeCredentialsForm from './components/ForceChangeCredentialsForm'
import ActionLink from '@/kit/shared/ActionLink'
import useTimeOutMessage from '@/kit/hooks/useTimeOutMessage'
import { useThemeStore } from '@/store/themeStore'
import { useAuth } from '@/auth'
import { Navigate } from 'react-router'

export const ForceChangeCredentialsBase = () => {
    const [message, setMessage] = useTimeOutMessage()

    const mode = useThemeStore((state) => state.mode)
    const { authenticated, user, signOut } = useAuth()

    // The API token is what unlocks the two whitelisted endpoints — without a
    // session this screen can do nothing.
    if (!authenticated) {
        return <Navigate replace to="/sign-in" />
    }

    // Reached directly by a normal user — nothing to rotate, send them in.
    if (!user.mustChangeCredentials) {
        return <Navigate replace to="/" />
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
            <div className="mb-10">
                <h2 className="mb-2">Change your credentials</h2>
                <p className="font-semibold heading-text">
                    Your account is using default credentials. Set a new email
                    and password to continue.
                </p>
            </div>
            {message && (
                <Alert showIcon className="mb-4" type="danger">
                    <span className="break-all">{message}</span>
                </Alert>
            )}
            <ForceChangeCredentialsForm setMessage={setMessage} />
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

const ForceChangeCredentials = () => {
    return <ForceChangeCredentialsBase />
}

export default ForceChangeCredentials
