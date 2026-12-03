import classNames from 'classnames'
import type { NotificationFilter } from '@/domain/interfaces/INotification'
import type { NotificationsFilterBarProps } from '../../interfaces'

const tabs: Array<{ key: NotificationFilter; label: string }> = [
    { key: 'all', label: 'All' },
    { key: 'unread', label: 'Unread' },
    { key: 'archived', label: 'Archived' },
]

const NotificationsFilterBar = ({
    filter,
    onChange,
}: NotificationsFilterBarProps) => {
    return (
        <div className="flex items-center gap-2">
            {tabs.map((t) => (
                <button
                    key={t.key}
                    type="button"
                    className={classNames(
                        'px-3 py-1.5 rounded-lg text-sm font-medium border',
                        filter === t.key
                            ? 'bg-gray-900 text-white border-gray-900 dark:bg-white dark:text-gray-900 dark:border-white'
                            : 'bg-transparent text-gray-700 border-gray-200 hover:bg-gray-100 dark:text-gray-200 dark:border-gray-700 dark:hover:bg-gray-800',
                    )}
                    onClick={() => onChange(t.key)}
                >
                    {t.label}
                </button>
            ))}
        </div>
    )
}

export default NotificationsFilterBar
