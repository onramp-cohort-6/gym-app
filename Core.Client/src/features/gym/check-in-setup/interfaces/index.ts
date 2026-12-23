import type {
    CheckInQrDto,
    JoinCodeDto,
} from '@/infrastructure/api/gym/checkInApi'

/** `unavailable`: the server has no real answer for this route yet (501). */
export type LoadStatus = 'loading' | 'ready' | 'unavailable' | 'error'

export interface Loaded<T> {
    status: LoadStatus
    data: T | null
}

/** The change waiting for the user's confirmation. */
export type PendingAction = 'rotateQr' | 'newJoinCode'

export interface CheckInSetupState {
    qr: Loaded<CheckInQrDto>
    joinCode: Loaded<JoinCodeDto>
    canRegenerateJoinCode: boolean
    pending: PendingAction | null
    isConfirmOpen: boolean
    isSaving: boolean
    reload: () => void
    ask: (action: PendingAction) => void
    cancel: () => void
    confirm: () => void
    print: () => void
}

export interface QrCardProps {
    qr: Loaded<CheckInQrDto>
    onPrint: () => void
    onRotate: () => void
    onRetry: () => void
}

export interface JoinCodeCardProps {
    joinCode: Loaded<JoinCodeDto>
    canRegenerate: boolean
    onRegenerate: () => void
    onRetry: () => void
}

export interface LoadMessageProps {
    status: LoadStatus
    onRetry: () => void
}

export interface PrintPosterProps {
    gymName: string
    qrToken: string
}
