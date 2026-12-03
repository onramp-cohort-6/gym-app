import type { ReactNode } from 'react'

export interface LedgerChipSelectOption {
    value: string
    label: ReactNode
    /** Keep the sheet open after selecting (a dependent input follows). */
    keepOpen?: boolean
}

export interface LedgerChipSelectProps {
    /** Currently selected option value. */
    value: string
    options: LedgerChipSelectOption[]
    onChange: (value: string) => void
    /** Sheet title; defaults to the chip's own label. */
    title?: string
    /** Chip text override — defaults to the selected option's label. */
    chipLabel?: ReactNode
    chipIcon?: ReactNode
    chipClassName?: string
    /** Extra content rendered under the option list (e.g. a last-N input). */
    children?: ReactNode
}
