import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Spinner from '@/kit/ui/Spinner'
import type { LoadMessageProps } from '../interfaces'

/** What a card shows instead of its content while it is not ready. */
const LoadMessage = ({ status, onRetry }: LoadMessageProps) => {
    const { t } = useTranslation()

    if (status === 'loading') return <Spinner size={32} />

    if (status === 'unavailable') {
        return <p className="text-sm">{t('gym.checkIn.unavailable')}</p>
    }

    return (
        <div className="flex flex-col items-start gap-2">
            <p className="text-sm">{t('gym.checkIn.loadFailed')}</p>
            <Button size="sm" onClick={onRetry}>
                {t('gym.checkIn.retry')}
            </Button>
        </div>
    )
}

export default LoadMessage
