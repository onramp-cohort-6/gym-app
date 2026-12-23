import type { MemberLookupDto } from '@/infrastructure/api/gym/gymAdminApi'
import type {
    MemberPointsDto,
    PointTransactionDto,
} from '@/infrastructure/api/gym/pointsApi'

export interface AdjustPointsState {
    search: string
    setSearch: (value: string) => void
    matches: MemberLookupDto[]
    searchError: string
    member: MemberLookupDto | null
    selectMember: (member: MemberLookupDto) => void
    points: MemberPointsDto | null
    transactions: PointTransactionDto[]
    hasMore: boolean
    loadMore: () => void
    loadError: string
    amount: string
    setAmount: (value: string) => void
    reason: string
    setReason: (value: string) => void
    formError: string
    /** Checks the form and opens the confirmation. */
    ask: () => void
    confirmAmount: string
    isConfirmOpen: boolean
    isSaving: boolean
    close: () => void
    confirm: () => void
}

export interface MemberSearchProps {
    state: AdjustPointsState
}

export interface MemberPanelProps {
    state: AdjustPointsState
}
