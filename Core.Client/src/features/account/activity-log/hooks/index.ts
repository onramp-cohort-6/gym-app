import { useState, useEffect, useCallback } from 'react'
import { useSessionUser } from '@/store/authStore'
import { apiGetAccountLogs } from '@/infrastructure/api/accountLogApi'
import type { ActivityGroup } from '@/infrastructure/api/accountLogApi'
import type { ActivityLogState } from '../interfaces'

const ALL_TYPES = [
    'UPDATE-TICKET',
    'COMMENT',
    'COMMENT-MENTION',
    'ASSIGN-TICKET',
    'ADD-TAGS-TO-TICKET',
    'ADD-FILES-TO-TICKET',
    'CREATE-TICKET',
]

export default function useActivityLogState(): ActivityLogState {
    const { user } = useSessionUser()
    const isAdmin = (user.authority ?? []).includes('admin')

    const [activities, setActivities] = useState<ActivityGroup[]>([])
    const [activityIndex, setActivityIndex] = useState(1)
    const [isLoading, setIsLoading] = useState(false)
    const [loadable, setLoadable] = useState(false)
    const [selectedTypes, setSelectedTypes] = useState<string[]>(ALL_TYPES)
    const [showMentionedOnly, setShowMentionedOnly] = useState(false)
    const [userFilter, setUserFilter] = useState('')

    const fetchLogs = useCallback(async (index: number) => {
        setIsLoading(true)
        try {
            const res = await apiGetAccountLogs({ activityIndex: index })
            if (res.data) {
                setActivities(res.data.data)
                setLoadable(res.data.loadable)
            }
        } finally {
            setIsLoading(false)
        }
    }, [])

    useEffect(() => {
        fetchLogs(1)
    }, [fetchLogs])

    const handleFilterChange = (type: string) =>
        setSelectedTypes((prev) =>
            prev.includes(type)
                ? prev.filter((t) => t !== type)
                : [...prev, type],
        )

    const handleLoadMore = () => {
        const next = activityIndex + 1
        setActivityIndex(next)
        fetchLogs(next)
    }

    const handleCheckboxChange = (val: boolean) => setShowMentionedOnly(val)

    return {
        isAdmin,
        activities,
        isLoading,
        loadable,
        selectedTypes,
        showMentionedOnly,
        userFilter,
        setUserFilter,
        handleFilterChange,
        handleLoadMore,
        handleCheckboxChange,
    }
}
