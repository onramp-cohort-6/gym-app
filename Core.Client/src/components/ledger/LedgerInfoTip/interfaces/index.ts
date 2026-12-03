import type { ReactNode } from 'react'

export interface LedgerInfoTipProps {
    /** Rich tip content — paragraphs, lists, bold terms all allowed. */
    content: ReactNode
    /** aria-label on the trigger button. */
    label?: string
    className?: string
}
