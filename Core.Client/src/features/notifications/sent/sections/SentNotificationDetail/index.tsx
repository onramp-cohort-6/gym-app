import Button from '@/kit/ui/Button'
import Tag from '@/kit/ui/Tag'
import type { SentNotificationDetailProps } from '../../interfaces'
import { formatApiDateTime } from '@/utils/parseApiDate'

const SentNotificationDetail = ({
    open,
    loading,
    detail,
    onClose,
}: SentNotificationDetailProps) => {
    if (!open) return null

    return (
        <div className="rounded-xl border border-gray-200 dark:border-gray-700 p-4">
            <div className="flex items-center justify-between">
                <h5>Notification Detail</h5>
                <Button size="sm" variant="plain" onClick={onClose}>
                    Close
                </Button>
            </div>

            {loading && (
                <div className="text-sm text-gray-500 mt-2">Loading...</div>
            )}

            {!loading && !detail && (
                <div className="text-sm text-gray-500 mt-2">No detail</div>
            )}

            {!loading && detail && (
                <div className="mt-4 space-y-3">
                    <div>
                        <div className="text-sm font-medium">Title</div>
                        <div className="text-sm">{detail.title}</div>
                    </div>

                    <div>
                        <div className="text-sm font-medium">Body</div>
                        <div className="text-sm whitespace-pre-wrap">
                            {detail.body}
                        </div>
                    </div>

                    {detail.link && (
                        <div>
                            <div className="text-sm font-medium">Link</div>
                            <div className="text-sm">{detail.link}</div>
                        </div>
                    )}

                    <div className="grid grid-cols-2 md:grid-cols-4 gap-3">
                        <div className="rounded-lg border border-gray-200 dark:border-gray-700 p-3">
                            <div className="text-xs text-gray-500">
                                Recipients
                            </div>
                            <div className="text-lg font-semibold">
                                {detail.recipientCount}
                            </div>
                        </div>
                        <div className="rounded-lg border border-gray-200 dark:border-gray-700 p-3">
                            <div className="text-xs text-gray-500">Read</div>
                            <div className="text-lg font-semibold">
                                {detail.readCount}
                            </div>
                        </div>
                        <div className="rounded-lg border border-gray-200 dark:border-gray-700 p-3">
                            <div className="text-xs text-gray-500">Unread</div>
                            <div className="text-lg font-semibold">
                                {detail.unreadCount}
                            </div>
                        </div>
                        <div className="rounded-lg border border-gray-200 dark:border-gray-700 p-3">
                            <div className="text-xs text-gray-500">
                                Archived
                            </div>
                            <div className="text-lg font-semibold">
                                {detail.archivedCount}
                            </div>
                        </div>
                    </div>

                    <div className="flex items-center gap-2">
                        <Tag className="border border-gray-200">
                            Type: {detail.type}
                        </Tag>
                        <Tag className="border border-gray-200">
                            Scope: {detail.targetScope}
                        </Tag>
                    </div>

                    {detail.expiresAt && (
                        <div className="text-sm text-gray-600 dark:text-gray-300">
                            Expires: {formatApiDateTime(detail.expiresAt)}
                        </div>
                    )}
                </div>
            )}
        </div>
    )
}

export default SentNotificationDetail
