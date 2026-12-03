import type { ReactNode } from 'react'

export interface LedgerStatRowProps {
    children: ReactNode
    /** Columns at the xl breakpoint (2 on mobile, 3 on md). Default 4. */
    columns?: 3 | 4 | 5
}
