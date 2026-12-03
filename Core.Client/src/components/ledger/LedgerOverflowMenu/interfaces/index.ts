import type { ReactNode } from 'react'

export interface LedgerOverflowMenuItem {
    key: string
    label: ReactNode
    icon?: ReactNode
    onClick: () => void
    disabled?: boolean
    loading?: boolean
    /** Rose text — cancel/delete-style actions. */
    danger?: boolean
    /** Trailing check (toggle states, e.g. "Show archived"). */
    checked?: boolean
}

export interface LedgerOverflowMenuProps {
    items: LedgerOverflowMenuItem[]
    /** aria-label on the ⋯ trigger. */
    label?: string
    className?: string
}
