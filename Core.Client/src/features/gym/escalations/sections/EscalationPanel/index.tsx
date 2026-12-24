import { useTranslation } from 'react-i18next'
import dayjs from 'dayjs'
import Alert from '@/kit/ui/Alert'
import Button from '@/kit/ui/Button'
import Spinner from '@/kit/ui/Spinner'
import Tag from '@/kit/ui/Tag'
import { parseTimestamp } from '@/infrastructure/api/gym/dates'
import { STATUS_CLASS } from '../../constants'
import Conversation from './Conversation'
import ReplyForm from './ReplyForm'
import type { EscalationPanelProps } from '../../interfaces'

const format = (timestamp: string) =>
    dayjs(parseTimestamp(timestamp)).format('D MMM YYYY, HH:mm')

/** One escalation in the drawer. Only an open one can be answered or closed; the others are read only. */
const EscalationPanel = (props: EscalationPanelProps) => {
    const { escalation, loadError, retry } = props
    const { t } = useTranslation()

    if (loadError) {
        return (
            <Alert showIcon type="danger" title={loadError}>
                <Button size="sm" onClick={retry}>
                    {t('gym.escalations.retry')}
                </Button>
            </Alert>
        )
    }
    if (!escalation) {
        return (
            <div className="flex justify-center py-10">
                <Spinner size={32} />
            </div>
        )
    }

    return (
        <div className="flex flex-col gap-6">
            <section>
                <div className="mb-2 flex items-center justify-between gap-2">
                    <span className="font-semibold">
                        {escalation.member.displayName}
                    </span>
                    <Tag className={STATUS_CLASS[escalation.status]}>
                        {t(`gym.escalations.statuses.${escalation.status}`)}
                    </Tag>
                </div>
                <p className="mb-2 text-base whitespace-pre-wrap" dir="auto">
                    {escalation.question}
                </p>
                <p className="text-xs">
                    {t(`gym.escalations.reasons.${escalation.reason}`)}
                    {' · '}
                    {format(escalation.createdAt)}
                </p>
                {escalation.assignedToName && (
                    <p className="text-xs">
                        {t('gym.escalations.assignedTo', {
                            name: escalation.assignedToName,
                            interpolation: { escapeValue: false },
                        })}
                    </p>
                )}
                {escalation.answeredAt && (
                    <p className="text-xs">
                        {t('gym.escalations.answeredOn', {
                            date: format(escalation.answeredAt),
                            interpolation: { escapeValue: false },
                        })}
                    </p>
                )}
            </section>
            <Conversation messages={escalation.recentMessages} />
            {escalation.status === 'Open' ? (
                <ReplyForm
                    {...props}
                    hasDraft={Boolean(escalation.draftReply)}
                />
            ) : (
                <p>{t('gym.escalations.readOnly')}</p>
            )}
        </div>
    )
}

export default EscalationPanel
