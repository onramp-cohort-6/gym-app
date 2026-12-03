import { useState } from 'react'
import Card from '@/kit/ui/Card'
import Button from '@/kit/ui/Button'
import Spinner from '@/kit/ui/Spinner'
import dayjs from 'dayjs'
import {
    PiPlusDuotone,
    PiPencilDuotone,
    PiTrashDuotone,
    PiEyeDuotone,
    PiArrowsClockwiseDuotone,
} from 'react-icons/pi'
import type { UserActivitySectionProps } from '../../interfaces'
import type { IActivityLog } from '@/domain/interfaces/IActivityLog'
import { parseApiDate } from '@/utils/parseApiDate'

const PAGE_SIZE = 10

const ActionIcon = ({ action }: { action: string }) => {
    switch (action) {
        case 'Create':
            return <PiPlusDuotone />
        case 'Update':
            return <PiPencilDuotone />
        case 'Delete':
            return <PiTrashDuotone />
        case 'View':
            return <PiEyeDuotone />
        default:
            return <PiArrowsClockwiseDuotone />
    }
}

const groupByDate = (logs: IActivityLog[]) => {
    const groups: Record<string, IActivityLog[]> = {}
    for (const log of logs) {
        const date = dayjs(parseApiDate(log.createdAt)).format('DD MMMM')
        if (!groups[date]) groups[date] = []
        groups[date].push(log)
    }
    return groups
}

const UserActivitySection = ({
    activityLog,
    loading,
}: UserActivitySectionProps) => {
    const [visibleCount, setVisibleCount] = useState(PAGE_SIZE)

    if (loading) {
        return (
            <div className="flex justify-center py-10">
                <Spinner size={36} />
            </div>
        )
    }

    if (!activityLog.length) {
        return (
            <p className="text-center text-gray-400 py-10">No activity found</p>
        )
    }

    const visible = activityLog.slice(0, visibleCount)
    const groups = groupByDate(visible)
    const hasMore = visibleCount < activityLog.length

    return (
        <div>
            {Object.entries(groups).map(([date, logs]) => (
                <div key={date} className="mb-4">
                    <div className="mb-4 font-bold uppercase flex items-center gap-4">
                        <span className="w-[70px] heading-text whitespace-nowrap">
                            {date}
                        </span>
                        <div className="border-b border-2 border-gray-200 dark:border-gray-600 border-dashed w-full" />
                    </div>
                    <div className="flex flex-col gap-4">
                        {logs.map((log) => (
                            <div key={log.id} className="flex items-center">
                                <span className="font-semibold w-[100px] text-sm shrink-0">
                                    {dayjs(parseApiDate(log.createdAt)).format(
                                        'h:mm A',
                                    )}
                                </span>
                                <Card
                                    className="max-w-[600px] w-full"
                                    bodyClass="py-3"
                                >
                                    <div className="flex items-center gap-4">
                                        <div className="text-primary text-3xl">
                                            <ActionIcon action={log.action} />
                                        </div>
                                        <div>
                                            <h6 className="font-bold">
                                                {log.entityType} {log.action}
                                            </h6>
                                            <p className="font-semibold text-sm text-gray-500">
                                                {log.actorDisplayName ??
                                                    log.actorEmail ??
                                                    'System'}
                                                {log.ipAddress
                                                    ? ` · IP: ${log.ipAddress}`
                                                    : ''}
                                            </p>
                                        </div>
                                    </div>
                                </Card>
                            </div>
                        ))}
                    </div>
                </div>
            ))}
            <div className="text-center mt-4">
                {hasMore ? (
                    <Button
                        onClick={() => setVisibleCount((c) => c + PAGE_SIZE)}
                    >
                        Load More
                    </Button>
                ) : (
                    <span className="font-semibold h-[40px] flex items-center justify-center">
                        No more activities
                    </span>
                )}
            </div>
        </div>
    )
}

export default UserActivitySection
