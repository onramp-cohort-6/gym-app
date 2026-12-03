import type { ReactNode } from 'react'

export interface LedgerMobileRowProps {
    /** Leading visual — icon, dot, pill. Fixed width, vertically centred. */
    leading?: ReactNode
    /** Primary line — truncated. */
    primary: ReactNode
    /** Muted caption under the primary line — truncated. */
    secondary?: ReactNode
    /** Right-aligned value block (amount, status tag…). */
    trailing?: ReactNode
    /** Muted caption under the trailing block. */
    trailingCaption?: ReactNode
    /** When set the row renders as a full-width button. */
    onClick?: () => void
    className?: string
}
