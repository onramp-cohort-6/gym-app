import { useTranslation } from 'react-i18next'
import Alert from '@/kit/ui/Alert'
import Button from '@/kit/ui/Button'
import Loading from '@/kit/shared/Loading'
import ActionLink from '@/kit/shared/ActionLink'
import { formatApiDateTime } from '@/utils/parseApiDate'
import useMfaResetCancel from './hooks'
import type { MfaResetCancelProps } from './interfaces'

/**
 * Opened from the link in the "your two-factor reset is scheduled" email. Shows where the reset stands and lets
 * the owner cancel it while it is still pending. Public and not gated by a coming-soon flag: stopping a pending
 * reset must always work.
 */
export const MfaResetCancelBase = ({
    signInUrl = '/sign-in',
}: MfaResetCancelProps) => {
    const { t } = useTranslation()
    const { phase, status, isCancelling, message, cancelReset } =
        useMfaResetCancel()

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

    if (phase === 'loading') {
        return (
            <div className="flex flex-auto flex-col h-[30vh]">
                <Loading loading={true} />
            </div>
        )
    }

    if (phase === 'invalid') {
        return (
            <div>
                <h3 className="mb-2">{t('policy.mfaReset.cancelTitle')}</h3>
                <Alert showIcon className="mb-4" type="danger">
                    {t('policy.mfaReset.invalidLink')}
                </Alert>
                {backToSignIn}
            </div>
        )
    }

    if (phase === 'error' || !status) {
        return (
            <div>
                <h3 className="mb-2">{t('policy.mfaReset.cancelTitle')}</h3>
                <Alert showIcon className="mb-4" type="danger">
                    {t('policy.mfaReset.loadFailed')}
                </Alert>
                {backToSignIn}
            </div>
        )
    }

    return (
        <div>
            <h3 className="mb-2">{t('policy.mfaReset.cancelTitle')}</h3>

            {status.status === 'Pending' && (
                <>
                    <p className="font-semibold heading-text mb-2">
                        {t('policy.mfaReset.pendingBody', {
                            when: formatApiDateTime(status.completesAt),
                        })}
                    </p>
                    <p className="text-sm text-gray-500 mb-4">
                        {t('policy.mfaReset.pendingHint')}
                    </p>
                    {message && (
                        <Alert showIcon className="mb-4" type="danger">
                            {message}
                        </Alert>
                    )}
                    <Button
                        block
                        variant="solid"
                        loading={isCancelling}
                        onClick={() => void cancelReset()}
                    >
                        {isCancelling
                            ? t('policy.mfaReset.cancelling')
                            : t('policy.mfaReset.cancelButton')}
                    </Button>
                </>
            )}

            {status.status === 'Processing' && (
                <Alert showIcon type="warning">
                    {t('policy.mfaReset.processing')}
                </Alert>
            )}

            {status.status === 'Completed' && (
                <Alert showIcon type="warning">
                    {t('policy.mfaReset.completed', {
                        when: formatApiDateTime(status.resolvedAt),
                    })}
                </Alert>
            )}

            {status.status === 'Cancelled' && (
                <Alert showIcon type="success">
                    {t('policy.mfaReset.cancelled')}
                </Alert>
            )}

            {backToSignIn}
        </div>
    )
}

const MfaResetCancel = () => {
    return <MfaResetCancelBase />
}

export default MfaResetCancel
