import { useTranslation } from 'react-i18next'
import Alert from '@/kit/ui/Alert'
import Button from '@/kit/ui/Button'
import ActionLink from '@/kit/shared/ActionLink'
import MfaVerifyForm from './components/MfaVerifyForm'
import useTimeOutMessage from '@/kit/hooks/useTimeOutMessage'
import useAppSettings from '@/hooks/useAppSettings'
import { ComingSoonBadge } from '@/components/ComingSoon'
import { useLocation, useNavigate, Navigate } from 'react-router'
import type { MfaVerifyLocationState } from '@/@types/auth'

type MfaVerifyProps = {
    signInUrl?: string
    /** Where the delayed email reset is requested (Phase 8). */
    resetUrl?: string
}

export const MfaVerifyBase = ({
    signInUrl = '/sign-in',
    resetUrl = '/mfa-reset',
}: MfaVerifyProps) => {
    const { t } = useTranslation()
    const [message, setMessage] = useTimeOutMessage()
    const { mfaResetByEmail } = useAppSettings()
    const navigate = useNavigate()
    const location = useLocation()
    const state = location.state as MfaVerifyLocationState | null

    // No challenge to verify — either a direct visit or a refresh (the
    // challenge token only ever arrives via SignIn's navigate(state)). Send
    // back to sign-in rather than rendering a broken form.
    if (!state?.challengeToken) {
        return <Navigate replace to={signInUrl} />
    }

    return (
        <div>
            <div className="mb-8">
                <h2 className="mb-2">Two-factor verification</h2>
                <p className="font-semibold heading-text">
                    Confirm it&apos;s you to finish signing in
                </p>
            </div>
            {message && (
                <Alert showIcon className="mb-4" type="danger">
                    <span className="break-all">{message}</span>
                </Alert>
            )}
            <MfaVerifyForm
                challengeToken={state.challengeToken}
                availableChannels={state.availableChannels}
                preferredChannel={state.preferredChannel}
                email={state.email}
                setMessage={setMessage}
            />
            <div className="mt-6 text-center">
                <p className="text-sm text-gray-500 mb-1">
                    {t('policy.mfaVerify.lostAccess')}
                </p>
                <div className="flex items-center justify-center gap-2">
                    <Button
                        type="button"
                        size="sm"
                        variant="plain"
                        disabled={!mfaResetByEmail}
                        onClick={() =>
                            navigate(resetUrl, {
                                state: { identifier: state.email ?? '' },
                            })
                        }
                    >
                        {t('policy.mfaVerify.resetByEmail')}
                    </Button>
                    {!mfaResetByEmail && (
                        <ComingSoonBadge feature="mfaResetByEmail" />
                    )}
                </div>
            </div>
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
        </div>
    )
}

const MfaVerify = () => {
    return <MfaVerifyBase />
}

export default MfaVerify
