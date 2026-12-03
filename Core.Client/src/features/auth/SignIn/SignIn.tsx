import Logo from '@/kit/template/Logo'
import Alert from '@/kit/ui/Alert'
import SignInForm from './components/SignInForm'
import ActionLink from '@/kit/shared/ActionLink'
import useTimeOutMessage from '@/kit/hooks/useTimeOutMessage'
import useAppSettings from '@/hooks/useAppSettings'
import GoogleContinue from '@/components/GoogleSignIn/GoogleContinue'
import { useThemeStore } from '@/store/themeStore'

type SignInProps = {
    signUpUrl?: string
    forgetPasswordUrl?: string
    disableSubmit?: boolean
}

export const SignInBase = ({
    signUpUrl = '/sign-up',
    forgetPasswordUrl = '/forgot-password',
    disableSubmit,
}: SignInProps) => {
    const [message, setMessage] = useTimeOutMessage()

    const mode = useThemeStore((state) => state.mode)
    // The link only exists while emailed-code reset works (public settings: passwordResetByEmail).
    const { passwordResetByEmail, signUpOpen } = useAppSettings()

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
                <h2 className="mb-2">Welcome back!</h2>
                <p className="font-semibold heading-text">
                    Please enter your credentials to sign in!
                </p>
            </div>
            {message && (
                <Alert showIcon className="mb-4" type="danger">
                    <span className="break-all">{message}</span>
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
                                Forgot password
                            </ActionLink>
                        </div>
                    ) : undefined
                }
            />
            <GoogleContinue text="signin_with" setMessage={setMessage} />
            {signUpOpen && (
                <div>
                    <div className="mt-6 text-center">
                        <span>{`Don't have an account yet?`} </span>
                        <ActionLink
                            to={signUpUrl}
                            className="heading-text font-bold"
                            themeColor={false}
                        >
                            Sign up
                        </ActionLink>
                    </div>
                </div>
            )}
        </>
    )
}

const SignIn = () => {
    return <SignInBase />
}

export default SignIn
