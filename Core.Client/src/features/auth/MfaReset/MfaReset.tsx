import { useState } from 'react'
import { useLocation } from 'react-router'
import { useTranslation } from 'react-i18next'
import Alert from '@/kit/ui/Alert'
import Loading from '@/kit/shared/Loading'
import ActionLink from '@/kit/shared/ActionLink'
import useTimeOutMessage from '@/kit/hooks/useTimeOutMessage'
import useAppSettings from '@/hooks/useAppSettings'
import { ComingSoonNotice } from '@/components/ComingSoon'
import MfaResetForm from './components/MfaResetForm'
import type { MfaResetProps } from './interfaces'

/**
 * Delayed self-service MFA reset by email (Phase 8, lost-device path 2): the user who lost every second
 * factor asks for it here, from the sign-in challenge screen. The page only works while the public settings
 * say `mfaResetByEmail` (the email service is active); otherwise it shows the coming-soon notice and makes
 * no request. The confirmation is always the same neutral sentence, whether or not the account exists.
 */
export const MfaResetBase = ({ signInUrl = '/sign-in' }: MfaResetProps) => {
    const { t } = useTranslation()
    const [requested, setRequested] = useState(false)
    const [message, setMessage] = useTimeOutMessage()
    const { isLoading, mfaResetByEmail } = useAppSettings()
    const location = useLocation()
    const initialIdentifier =
        (location.state as { identifier?: string | null } | null)?.identifier ??
        ''

    const backToSignIn = (
        <div className="mt-4 text-center">
            <span>{t('policy.mfaReset.backTo')} </span>
            <ActionLink
                to={signInUrl}
                className="heading-text font-bold"
                themeColor={false}
            >
                {t('policy.mfaReset.signIn')}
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

    if (!mfaResetByEmail) {
        return (
            <div>
                <ComingSoonNotice
                    feature="mfaResetByEmail"
                    title={t('policy.mfaReset.title')}
                />
                {backToSignIn}
            </div>
        )
    }

    return (
        <div>
            <div className="mb-6">
                {requested ? (
                    <>
                        <h3 className="mb-2">
                            {t('policy.mfaReset.checkEmailTitle')}
                        </h3>
                        <p className="font-semibold heading-text">
                            {t('policy.mfaReset.checkEmailBody')}
                        </p>
                    </>
                ) : (
                    <>
                        <h3 className="mb-2">{t('policy.mfaReset.title')}</h3>
                        <p className="font-semibold heading-text">
                            {t('policy.mfaReset.intro')}
                        </p>
                        <p className="text-sm text-gray-500 mt-2">
                            {t('policy.mfaReset.delayNote')}
                        </p>
                    </>
                )}
            </div>
            {message && (
                <Alert showIcon className="mb-4" type="danger">
                    <span className="break-all">{message}</span>
                </Alert>
            )}
            <MfaResetForm
                initialIdentifier={initialIdentifier}
                requested={requested}
                setMessage={setMessage}
                onRequested={() => setRequested(true)}
            >
                <Alert showIcon type="info">
                    {t('policy.mfaReset.cancelNote')}
                </Alert>
            </MfaResetForm>
            {backToSignIn}
        </div>
    )
}

const MfaReset = () => {
    return <MfaResetBase />
}

export default MfaReset
