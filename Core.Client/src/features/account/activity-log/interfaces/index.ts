import type { ActivityGroup } from '@/infrastructure/api/accountLogApi'

export interface ActivityLogState {
    isAdmin: boolean
    activities: ActivityGroup[]
    isLoading: boolean
    loadable: boolean
    selectedTypes: string[]
    showMentionedOnly: boolean
    userFilter: string
    setUserFilter: (val: string) => void
    handleFilterChange: (type: string) => void
    handleLoadMore: () => void
    handleCheckboxChange: (val: boolean) => void
}

export interface LogActionProps {
    isAdmin: boolean
    selectedTypes: string[]
    showMentionedOnly: boolean
    userFilter: string
    onFilterChange: (type: string) => void
    onCheckboxChange: (val: boolean) => void
    onUserFilterChange: (val: string) => void
}

export interface LogProps {
    isAdmin: boolean
    isLoading: boolean
    loadable: boolean
    activities: ActivityGroup[]
    selectedTypes: string[]
    userFilter: string
    onLoadMore: () => void
}
