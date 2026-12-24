import { useTranslation } from 'react-i18next'
import Avatar from '@/kit/ui/Avatar'
import Button from '@/kit/ui/Button'
import Tag from '@/kit/ui/Tag'
import { formatApiDateTime } from '@/utils/parseApiDate'
import type { MessageListProps, MessageRowProps } from '../../interfaces'

const MessageRow = ({
    message,
    isRestoring,
    isRestoreDisabled,
    onHide,
    onRestore,
}: MessageRowProps) => {
    const { t } = useTranslation()

    return (
        <li className="flex items-start gap-3 py-3">
            <Avatar shape="circle" src={message.senderAvatarUrl ?? undefined}>
                {message.senderName.charAt(0).toUpperCase()}
            </Avatar>
            <div className="min-w-0 flex-1">
                <div className="flex flex-wrap items-center gap-x-2">
                    <span className="font-semibold" dir="auto">
                        {message.senderName}
                    </span>
                    <span className="text-xs text-gray-500 dark:text-gray-400">
                        {formatApiDateTime(message.sentAt)}
                    </span>
                </div>
                {message.status === 'Sent' && (
                    <p
                        className="mt-1 whitespace-pre-wrap break-words"
                        dir="auto"
                    >
                        {message.body}
                    </p>
                )}
                {message.status === 'Hidden' && (
                    <Tag className="mt-1">
                        {t('gym.generalChat.removedByStaff')}
                    </Tag>
                )}
                {message.status === 'Deleted' && (
                    <p className="mt-1 text-sm italic text-gray-500 dark:text-gray-400">
                        {t('gym.generalChat.deletedBySender')}
                    </p>
                )}
            </div>
            {message.status === 'Sent' && (
                <Button size="xs" onClick={() => onHide(message)}>
                    {t('gym.generalChat.remove')}
                </Button>
            )}
            {message.status === 'Hidden' && (
                <Button
                    size="xs"
                    loading={isRestoring}
                    disabled={isRestoreDisabled}
                    onClick={() => onRestore(message)}
                >
                    {t('gym.generalChat.restore')}
                </Button>
            )}
        </li>
    )
}

/** The channel's messages, newest first, with the staff actions. */
const MessageList = ({
    messages,
    restoringId,
    onHide,
    onRestore,
}: MessageListProps) => (
    <ul className="divide-y divide-gray-200 dark:divide-gray-700">
        {messages.map((message) => (
            <MessageRow
                key={message.id}
                message={message}
                isRestoring={restoringId === message.id}
                isRestoreDisabled={restoringId !== null}
                onHide={onHide}
                onRestore={onRestore}
            />
        ))}
    </ul>
)

export default MessageList
