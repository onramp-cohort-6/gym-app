import type { ReactNode } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import type {
    ListPageFormContext,
    ListPageState,
} from '@/components/ListPage/interfaces'
import type {
    ChallengeListItemDto,
    ChallengeStandingDto,
    ChallengeStatus,
    CreateChallengeRequest,
} from '@/infrastructure/api/gym/challengeApi'

export interface ChallengeFilters {
    status: ChallengeStatus | ''
}

export interface PublishState {
    challenge: ChallengeListItemDto | null
    isOpen: boolean
    isSaving: boolean
    close: () => void
    confirm: () => void
}

export interface StandingsState {
    challenge: ChallengeListItemDto | null
    isOpen: boolean
    rows: ChallengeStandingDto[]
    isLoading: boolean
    loadFailed: boolean
    hasMore: boolean
    open: (challenge: ChallengeListItemDto) => void
    close: () => void
    /** The next page, or the same page again after a failure. */
    loadMore: () => void
}

export interface ChallengesState {
    state: ListPageState<
        ChallengeListItemDto,
        CreateChallengeRequest,
        ChallengeFilters
    >
    columns: ColumnDef<ChallengeListItemDto>[]
    rowActions: (challenge: ChallengeListItemDto) => ReactNode
    publish: PublishState
    standings: StandingsState
    unavailable: boolean
}

export type ChallengeFormProps = ListPageFormContext<
    ChallengeListItemDto,
    CreateChallengeRequest
>

export interface ChallengeFields {
    title: string
    description: string
    coverMediaAssetId: string | null
    /** `datetime-local` values, in the browser's time zone. */
    startsAt: string
    endsAt: string
    /** Bonus points of places 1 to 3, as typed. */
    rewards: [string, string, string]
}

export interface ChallengeFormErrors {
    title?: string
    startsAt?: string
    endsAt?: string
    rewards?: (string | undefined)[]
}

export interface ChallengeFormState {
    fields: ChallengeFields
    errors: ChallengeFormErrors
    /** Published: the dates and rewards can no longer change. */
    isLocked: boolean
    isLoading: boolean
    loadFailed: boolean
    isUploading: boolean
    coverName: string
    set: <K extends keyof ChallengeFields>(
        key: K,
        value: ChallengeFields[K],
    ) => void
    setReward: (index: number, value: string) => void
    pickCover: (file: File) => void
    save: () => void
}

export interface StatusFilterProps {
    value: ChallengeStatus | ''
    onChange: (value: ChallengeStatus | '') => void
}

export interface StandingsDrawerProps {
    standings: StandingsState
}
