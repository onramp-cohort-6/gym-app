import type { ReactNode } from 'react'

export interface MfaResetProps {
    signInUrl?: string
}

export interface MfaResetFormProps {
    /** Pre-filled from the sign-in challenge (router state), editable. */
    initialIdentifier: string
    /** True once the request was accepted (always, for any account). */
    requested: boolean
    onRequested: () => void
    setMessage: (message: string) => void
    /** Shown instead of the form after the request. */
    children?: ReactNode
}
