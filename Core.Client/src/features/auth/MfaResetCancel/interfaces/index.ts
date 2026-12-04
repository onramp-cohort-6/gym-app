import type { MfaResetStatusDto } from '@/infrastructure/api/mfaApi'

export interface MfaResetCancelProps {
    signInUrl?: string
}

/** loading: reading the status; ready: `status` is set; invalid: unknown or missing token; error: could not load. */
export type MfaResetCancelPhase = 'loading' | 'ready' | 'invalid' | 'error'

export interface MfaResetCancelState {
    phase: MfaResetCancelPhase
    status: MfaResetStatusDto | null
    isCancelling: boolean
    /** Error text of the last failed cancel attempt, or empty. */
    message: string
    cancelReset: () => Promise<void>
}
