import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Card from '@/kit/ui/Card'
import Spinner from '@/kit/ui/Spinner'
import type { LoadMessageProps } from '../../interfaces'

const MESSAGE = {
    forbidden: 'gym.listing.adminOnly',
    unavailable: 'gym.listing.unavailable',
    error: 'gym.listing.loadFailed',
} as const

/** What the page shows instead of the listing while it is not ready. */
const LoadMessage = ({ status, onRetry }: LoadMessageProps) => {
    const { t } = useTranslation()

    if (status === 'loading') return <Spinner size={32} />

    return (
        <Card>
            <p>{t(MESSAGE[status])}</p>
            {status === 'error' && (
                <Button className="mt-4" size="sm" onClick={onRetry}>
                    {t('gym.listing.retry')}
                </Button>
            )}
        </Card>
    )
}

export default LoadMessage
