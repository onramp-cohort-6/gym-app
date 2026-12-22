import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import type { NoAccessMessageProps } from '../../interfaces'

const NoAccessMessage = ({ notice, onSignInAgain }: NoAccessMessageProps) => {
    const { t } = useTranslation()

    return (
        <div className="text-center">
            <h2 className="mb-2">{t('noAccess.title')}</h2>
            <p className="font-semibold heading-text mb-6">
                {t('noAccess.body')}
            </p>
            {notice && (
                <p className="mb-6 text-red-600" role="alert">
                    {t(`noAccess.${notice.kind}`, { gym: notice.gymName })}
                </p>
            )}
            <Button variant="solid" onClick={onSignInAgain}>
                {t('noAccess.signInAgain')}
            </Button>
        </div>
    )
}

export default NoAccessMessage
