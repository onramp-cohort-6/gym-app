import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Card from '@/kit/ui/Card'
import Tag from '@/kit/ui/Tag'
import LoadMessage from '../LoadMessage'
import type { JoinCodeCardProps } from '../../interfaces'

/** The code members type to join the gym. */
const JoinCodeCard = ({
    joinCode,
    canRegenerate,
    onRegenerate,
    onRetry,
}: JoinCodeCardProps) => {
    const { t } = useTranslation()

    return (
        <Card>
            <h5>{t('gym.checkIn.joinCodeTitle')}</h5>
            <p className="mt-1 mb-4 text-sm text-gray-500 dark:text-gray-400">
                {t('gym.checkIn.joinCodeHint')}
            </p>
            {joinCode.status === 'ready' && joinCode.data ? (
                <>
                    <div className="flex flex-wrap items-center gap-3">
                        <span
                            dir="ltr"
                            className="font-mono text-3xl font-bold tracking-widest"
                        >
                            {joinCode.data.joinCode}
                        </span>
                        {!joinCode.data.joinCodeActive && (
                            <Tag>{t('gym.checkIn.joinCodeOff')}</Tag>
                        )}
                    </div>
                    {canRegenerate && (
                        <Button className="mt-4" onClick={onRegenerate}>
                            {t('gym.checkIn.newJoinCode')}
                        </Button>
                    )}
                </>
            ) : (
                <LoadMessage status={joinCode.status} onRetry={onRetry} />
            )}
        </Card>
    )
}

export default JoinCodeCard
