import Logo from '@/kit/template/Logo'
import Alert from '@/kit/ui/Alert'
import SignInForm from './components/SignInForm'
import ActionLink from '@/kit/shared/ActionLink'
import useTimeOutMessage from '@/kit/hooks/useTimeOutMessage'
import useAppSettings from '@/hooks/useAppSettings'
import GoogleContinue from '@/components/GoogleSignIn/GoogleContinue'
import { useThemeStore } from '@/store/themeStore'
import { useTranslation } from 'react-i18next'
import { CONTACT_URL, toContactLink } from '@/configs/contact.config'

type SignInProps = {
    forgetPasswordUrl?: string
    disableSubmit?: boolean
}

export const SignInBase = ({
    forgetPasswordUrl = '/forgot-password',
    disableSubmit,
}: SignInProps) => {
    const [message, setMessage] = useTimeOutMessage()

    const mode = useThemeStore((state) => state.mode)
    // The link only exists while emailed-code reset works (public settings: passwordResetByEmail).
    const { passwordResetByEmail } = useAppSettings()
    const { t } = useTranslation()
    const contact = toContactLink(CONTACT_URL)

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
                <h2 className="mb-2">{t('signIn.title')}</h2>
                <p className="font-semibold heading-text">
                    {t('signIn.subtitle')}
                </p>
            </div>
            {message && (
                <Alert showIcon className="mb-4" type="danger">
                    <span className="break-words">{message}</span>
                </Alert>
            )}
            <SignInForm
                disableSubmit={disableSubmit}
                setMessage={setMessage}
                passwordHint={
                    passwordResetByEmail ? (
                        <div className="mb-7 mt-2">
                            <ActionLink
                                to={forgetPasswordUrl}
                                className="font-semibold heading-text mt-2 underline"
                                themeColor={false}
                            >
                                {t('signIn.forgotPassword')}
                            </ActionLink>
                        </div>
                    ) : undefined
                }
            />
            <GoogleContinue text="signin_with" setMessage={setMessage} />
            <p className="mt-6 text-center">
                {t('signIn.noSignUp.member')} {t('signIn.noSignUp.owner')}{' '}
                {contact ? (
                    <a
                        href={contact.href}
                        className="heading-text font-bold"
                        {...(contact.external
                            ? { target: '_blank', rel: 'noopener noreferrer' }
                            : {})}
                    >
                        {t('signIn.noSignUp.contact')}
                    </a>
                ) : (
                    <span className="heading-text font-bold">
                        {t('signIn.noSignUp.contact')}
                    </span>
                )}
            </p>
        </>
    )
}

const SignIn = () => {
    return <SignInBase />
}

export default SignIn
