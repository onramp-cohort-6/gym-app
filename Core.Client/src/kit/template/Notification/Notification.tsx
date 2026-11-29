import { useEffect, useMemo, useRef, useState } from 'react'
import classNames from 'classnames'
import withHeaderItem from '@/utils/hoc/withHeaderItem'
import Dropdown from '@/kit/ui/Dropdown'
import ScrollBar from '@/kit/ui/ScrollBar'
import Button from '@/kit/ui/Button'
import NotificationToggle from './NotificationToggle'
import { HiOutlineMailOpen } from 'react-icons/hi'
import isLastChild from '@/utils/isLastChild'
import useResponsive from '@/kit/hooks/useResponsive'
import { useNavigate } from 'react-router'
import {
    apiGetNotifications,
    apiGetUnreadCount,
    apiMarkAllRead,
} from '@/infrastructure/api/notificationApi'
import { useNotificationStore } from '@/store/notificationStore'
import { useNotificationHub } from '@/hooks/useNotificationHub'
import { formatApiDateTime } from '@/utils/parseApiDate'
import type { INotification } from '@/domain/interfaces/INotification'

import type { DropdownRef } from '@/kit/ui/Dropdown'

const notificationHeight = 'h-[280px]'

const _Notification = ({ className }: { className?: string }) => {
    const [notificationList, setNotificationList] = useState<INotification[]>(
        [],
    )
    const unreadCount = useNotificationStore((s) => s.unreadCount)
    const setUnreadCount = useNotificationStore((s) => s.setUnreadCount)

    const { larger } = useResponsive()

    const navigate = useNavigate()

    const notificationDropdownRef = useRef<DropdownRef>(null)

    const syncUnreadCount = async () => {
        try {
            const res = await apiGetUnreadCount()
            setUnreadCount(res.data?.count ?? 0)
        } catch {
            // ignore
        }
    }

    const loadLatest = async () => {
        try {
            const res = await apiGetNotifications({ page: 1, pageSize: 10 })
            setNotificationList(res.data?.items ?? [])
            if (typeof res.data?.unreadCount === 'number') {
                setUnreadCount(res.data.unreadCount)
            }
        } catch {
            // ignore
        }
    }

    useEffect(() => {
        void loadLatest()
        void syncUnreadCount()

        const id = window.setInterval(() => {
            void syncUnreadCount()
        }, 30_000)

        return () => window.clearInterval(id)
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [])

    useNotificationHub({
        onNewNotification: (n) => {
            setNotificationList((prev) => [n, ...prev].slice(0, 10))
        },
        onDeleted: (id) => {
            setNotificationList((prev) => prev.filter((x) => x.id !== id))
        },
    })

    const onMarkAllAsRead = () => {
        void (async () => {
            try {
                await apiMarkAllRead()
            } finally {
                await Promise.all([loadLatest(), syncUnreadCount()])
            }
        })()
    }

    const handleViewAllActivity = () => {
        navigate('/notifications')
        if (notificationDropdownRef.current) {
            notificationDropdownRef.current.handleDropdownClose()
        }
    }

    const typeAccent = useMemo(() => {
        return {
            Info: 'border-l-sky-500',
            Success: 'border-l-emerald-500',
            Warning: 'border-l-amber-500',
            Error: 'border-l-red-500',
            Announcement: 'border-l-purple-500',
        } as const
    }, [])

    return (
        <Dropdown
            ref={notificationDropdownRef}
            renderTitle={
                <NotificationToggle
                    dot={unreadCount > 0}
                    className={className}
                />
            }
            menuClass="min-w-[280px] md:min-w-[340px]"
            placement={larger.md ? 'bottom-end' : 'bottom'}
        >
            <Dropdown.Item variant="header">
                <div className="dark:border-gray-700 px-2 flex items-center justify-between mb-1">
                    <h6>Notifications</h6>
                    <Button
                        variant="plain"
                        shape="circle"
                        size="sm"
                        icon={<HiOutlineMailOpen className="text-xl" />}
                        title="Mark all as read"
                        onClick={onMarkAllAsRead}
                    />
                </div>
            </Dropdown.Item>
            <ScrollBar
                className={classNames('overflow-y-auto', notificationHeight)}
            >
                {notificationList.length > 0 &&
                    notificationList.map((item, index) => (
                        <div key={item.id}>
                            <div
                                className={classNames(
                                    'relative rounded-xl flex px-4 py-3 cursor-pointer hover:bg-gray-100 active:bg-gray-100 dark:hover:bg-gray-700 border-l-4',
                                    typeAccent[item.type],
                                )}
                                onClick={() => {
                                    navigate('/notifications')
                                    notificationDropdownRef.current?.handleDropdownClose()
                                }}
                            >
                                <div className="mx-3 flex-1">
                                    <div>
                                        <span className="font-semibold heading-text">
                                            {item.title}{' '}
                                        </span>
                                    </div>
                                    <span className="text-sm text-gray-600 dark:text-gray-300 line-clamp-2">
                                        {item.body}
                                    </span>
                                    <span className="text-xs text-gray-500">
                                        {formatApiDateTime(item.deliveredAt)}
                                    </span>
                                </div>
                            </div>
                            {!isLastChild(notificationList, index) ? (
                                <div className="border-b border-gray-200 dark:border-gray-700 my-2" />
                            ) : (
                                ''
                            )}
                        </div>
                    ))}
                {notificationList.length === 0 && (
                    <div
                        className={classNames(
                            'flex items-center justify-center',
                            notificationHeight,
                        )}
                    >
                        <div className="text-center">
                            <img
                                className="mx-auto mb-2 max-w-[150px]"
                                src="/img/others/no-notification.png"
                                alt="no-notification"
                            />
                            <h6 className="font-semibold">No notifications!</h6>
                            <p className="mt-1">Please Try again later</p>
                        </div>
                    </div>
                )}
            </ScrollBar>
            <Dropdown.Item variant="header">
                <div className="pt-4">
                    <Button
                        block
                        variant="solid"
                        onClick={handleViewAllActivity}
                    >
                        View All Activity
                    </Button>
                </div>
            </Dropdown.Item>
        </Dropdown>
    )
}

const Notification = withHeaderItem(_Notification)

export default Notification
