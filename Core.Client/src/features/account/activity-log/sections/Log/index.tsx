import dayjs from 'dayjs'
import Button from '@/kit/ui/Button'
import Loading from '@/kit/shared/Loading'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import Avatar from '@/kit/ui/Avatar'
import type { LogProps } from '../../interfaces'

const eventIcon: Record<string, string> = {
    'UPDATE-TICKET': '🔄',
    COMMENT: '💬',
    'COMMENT-MENTION': '@',
    'ASSIGN-TICKET': '👤',
    'ADD-TAGS-TO-TICKET': '🏷️',
    'ADD-FILES-TO-TICKET': '📎',
    'CREATE-TICKET': '✏️',
}

const Log = ({
    isAdmin,
    isLoading,
    loadable,
    activities,
    selectedTypes,
    userFilter,
    onLoadMore,
}: LogProps) => {
    const filtered = activities
        .map((group) => ({
            ...group,
            events: group.events.filter((e) => {
                if (!selectedTypes.includes(e.type)) return false
                if (isAdmin && userFilter) {
                    return (e.userName ?? '')
                        .toLowerCase()
                        .includes(userFilter.toLowerCase())
                }
                return true
            }),
        }))
        .filter((group) => group.events.length > 0)

    return (
        <Loading loading={isLoading}>
            <div className="flex flex-col gap-6">
                {filtered.map((group) => (
                    <AdaptiveCard key={group.id}>
                        <p className="font-semibold text-sm text-gray-500 mb-3">
                            {dayjs.unix(group.date).format('D MMM YYYY')}
                        </p>
                        <div className="flex flex-col gap-4">
                            {group.events.map((event, idx) => (
                                <div key={idx} className="flex gap-3">
                                    <div className="w-8 h-8 rounded-full bg-gray-100 dark:bg-gray-700 flex items-center justify-center text-sm shrink-0">
                                        {isAdmin && event.userImg ? (
                                            <Avatar
                                                src={event.userImg}
                                                size={32}
                                                shape="circle"
                                            />
                                        ) : (
                                            (eventIcon[event.type] ?? '•')
                                        )}
                                    </div>
                                    <div className="flex-1">
                                        <div className="text-sm flex items-center gap-1 flex-wrap">
                                            {event.userName && (
                                                <span className="font-medium">
                                                    {event.userName}
                                                </span>
                                            )}
                                            <span className="text-gray-500 text-xs">
                                                {event.type
                                                    .toLowerCase()
                                                    .replace(/-/g, ' ')}
                                            </span>
                                            {event.ticket && (
                                                <span className="text-primary text-xs">
                                                    {event.ticket}
                                                </span>
                                            )}
                                        </div>
                                        {event.comment && (
                                            <p className="text-sm text-gray-600 mt-1">
                                                {event.comment}
                                            </p>
                                        )}
                                        {event.tags &&
                                            event.tags.length > 0 && (
                                                <div className="flex gap-1 mt-1">
                                                    {event.tags.map((tag) => (
                                                        <span
                                                            key={tag}
                                                            className="text-xs bg-gray-100 dark:bg-gray-700 px-2 py-0.5 rounded"
                                                        >
                                                            {tag}
                                                        </span>
                                                    ))}
                                                </div>
                                            )}
                                        {event.files &&
                                            event.files.length > 0 && (
                                                <div className="flex gap-1 mt-1">
                                                    {event.files.map((file) => (
                                                        <span
                                                            key={file}
                                                            className="text-xs text-primary"
                                                        >
                                                            {file}
                                                        </span>
                                                    ))}
                                                </div>
                                            )}
                                        {event.assignee && (
                                            <p className="text-xs text-gray-500 mt-1">
                                                Assigned to{' '}
                                                <span className="font-medium">
                                                    {event.assignee}
                                                </span>
                                            </p>
                                        )}
                                        <p className="text-xs text-gray-400 mt-1">
                                            {dayjs
                                                .unix(event.dateTime)
                                                .format('HH:mm')}
                                        </p>
                                    </div>
                                </div>
                            ))}
                        </div>
                    </AdaptiveCard>
                ))}
                {filtered.length === 0 && !isLoading && (
                    <p className="text-center text-gray-400 py-8">
                        No activity found
                    </p>
                )}
                {loadable && (
                    <div className="flex justify-center">
                        <Button onClick={onLoadMore}>Load more</Button>
                    </div>
                )}
            </div>
        </Loading>
    )
}

export default Log
