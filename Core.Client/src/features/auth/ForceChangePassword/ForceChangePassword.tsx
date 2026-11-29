import Logo from '@/kit/template/Logo'
import Alert from '@/kit/ui/Alert'
import ForceChangePasswordForm from './components/ForceChangePasswordForm'
import ActionLink from '@/kit/shared/ActionLink'
import useTimeOutMessage from '@/kit/hooks/useTimeOutMessage'
import { useThemeStore } from '@/store/themeStore'
import { useAuth } from '@/auth'
import { useTranslation } from 'react-i18next'
import { Navigate } from 'react-router'

export const ForceChangePasswordBase = () => {
    const [message, setMessage] = useTimeOutMessage()
    const { t } = useTranslation()

    const mode = useThemeStore((state) => state.mode)
    const { authenticated, user, signOut } = useAuth()

    // Without a session the password endpoint cannot be called at all.
    if (!authenticated) {
        return <Navigate replace to="/sign-in" />
    }

    // Credentials rotation (email + password) has priority and its own screen.
    if (user.mustChangeCredentials) {
        return <Navigate replace to="/force-change-credentials" />
    }

    // Reached directly by a normal user — nothing to change, send them in.
    if (!user.mustChangePassword) {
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
                <h2 className="mb-2">{t('forcePassword.title')}</h2>
                <p className="font-semibold heading-text">
                    {t('forcePassword.subtitle')}
                </p>
            </div>
            {message && (
                <Alert showIcon className="mb-4" type="danger">
                    <span className="break-all">{message}</span>
                </Alert>
            )}
            <ForceChangePasswordForm setMessage={setMessage} />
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
                    {t('forcePassword.signOut')}
                </ActionLink>
            </div>
        </>
    )
}

const ForceChangePassword = () => {
    return <ForceChangePasswordBase />
}

export default ForceChangePassword
