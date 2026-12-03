import type { ReactNode } from 'react'

export interface LedgerSheetProps {
    isOpen: boolean
    onClose: () => void
    title?: string | ReactNode
    children: ReactNode
    /** Pinned action row at the bottom of the sheet/drawer. */
    footer?: ReactNode
    /** Drawer width on ≥md. Default 520. */
    width?: number | string
    /** Sheet height on phones. Default '90dvh'; 'auto' sizes to the content
     *  up to `maxHeight`. */
    height?: string
    /** Cap for `height="auto"` sheets. Default '90dvh'. */
    maxHeight?: string
    bodyClass?: string
    footerClass?: string
}
