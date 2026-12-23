import type { GymMemberDetailDto } from '@/infrastructure/api/gym/gymAdminApi'

/** `unavailable`: the server has no real answer for this route yet (501). */
export type MemberDetailsStatus =
    'loading' | 'ready' | 'notFound' | 'unavailable' | 'error'

export interface MemberDetailsState {
    status: MemberDetailsStatus
    member: GymMemberDetailDto | null
    /** The gym's currency code, or null when it has none. */
    currency: string | null
    reload: () => void
}

export interface ProfileCardProps {
    member: GymMemberDetailDto
}

export interface SubscriptionCardProps {
    subscription: GymMemberDetailDto['currentSubscription']
    currency: string | null
}

export interface DuesCardProps {
    dues: GymMemberDetailDto['openDues']
    currency: string | null
}

export interface FactProps {
    label: string
    value: string | number
}
