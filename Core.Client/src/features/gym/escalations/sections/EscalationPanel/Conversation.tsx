import { useTranslation } from 'react-i18next'
import dayjs from 'dayjs'
import { parseTimestamp } from '@/infrastructure/api/gym/dates'
import type { ConversationProps } from '../../interfaces'

/** The conversation's recent messages, oldest first, with the sources the assistant cited. */
const Conversation = ({ messages }: ConversationProps) => {
    const { t } = useTranslation()
    const ordered = [...messages].sort(
        (a, b) =>
            parseTimestamp(a.createdAt).getTime() -
            parseTimestamp(b.createdAt).getTime(),
    )

    return (
        <section>
            <h6 className="mb-2">{t('gym.escalations.conversation')}</h6>
            {ordered.length === 0 && <p>{t('gym.escalations.noMessages')}</p>}
            <ul className="flex flex-col gap-3">
                {ordered.map((message) => (
                    <li
                        key={message.id}
                        className="rounded-lg border border-gray-200 p-3 dark:border-gray-700"
                    >
                        <div className="mb-1 flex justify-between gap-2 text-xs">
                            <span className="font-semibold">
                                {t(`gym.escalations.roles.${message.role}`)}
                            </span>
                            <span>
                                {dayjs(
                                    parseTimestamp(message.createdAt),
                                ).format('D MMM YYYY, HH:mm')}
                            </span>
                        </div>
                        <p className="whitespace-pre-wrap" dir="auto">
                            {message.content}
                        </p>
                        {message.citations.length > 0 && (
                            <ul className="mt-2 flex flex-col gap-1 text-xs">
                                {message.citations.map((citation) => (
                                    <li key={citation.rank} dir="auto">
                                        <span className="font-semibold">
                                            [{citation.rank}] {citation.title}
                                        </span>
                                        <span className="block">
                                            {citation.snippet}
                                        </span>
                                    </li>
                                ))}
                            </ul>
                        )}
                    </li>
                ))}
            </ul>
        </section>
    )
}

export default Conversation
