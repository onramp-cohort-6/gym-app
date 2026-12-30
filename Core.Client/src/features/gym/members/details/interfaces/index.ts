import type { GymMemberDetailDto } from '@/infrastructure/api/gym/gymAdminApi'

/** `unavailable`: the server has no real answer for this route yet (501). */
export type MemberDetailsStatus =
    'loading' | 'ready' | 'notFound' | 'unavailable' | 'error'

export interface MemberDetailsState {
    status: MemberDetailsStatus
    member: GymMemberDetailDto | null
    /** The gym's currency code, or null when it has none. */
    currency: string | null
    /** Whether `gym.memberships` is on: the subscription card. */
    showSubscription: boolean
    /** Whether `gym.accounting` is on: the dues card. */
    showDues: boolean
    reload: () => void
}

export type LeaveChoice = 'hide' | 'keep'

export interface LeaveChoiceState {
    /** The member left and the viewer holds `users.manage`. */
    canChoose: boolean
    /** What the last save answered, or null: no route reads the current value. */
    contentHidden: boolean | null
    /** The choice the confirm dialog asks about. */
    pending: LeaveChoice
    isConfirmOpen: boolean
    isSaving: boolean
    ask: (choice: LeaveChoice) => void
    cancel: () => void
    confirm: () => Promise<void>
}

export interface LeaveChoiceCardProps {
    memberName: string
    choice: LeaveChoiceState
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
