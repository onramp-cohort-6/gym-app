import type { ReactNode } from 'react'

export interface LedgerChipProps {
    label: ReactNode
    icon?: ReactNode
    /** Trailing caret — signals "opens a picker". */
    caret?: boolean
    /** Trailing badge (e.g. an active-filter count). */
    badge?: ReactNode
    selected?: boolean
    disabled?: boolean
    onClick?: () => void
    className?: string
    /** Removable chip — renders an ✕ that calls this. */
    onRemove?: () => void
}
