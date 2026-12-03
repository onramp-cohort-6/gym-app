import { useCallback, useState } from 'react'
import useIsPhone from '@/hooks/useIsPhone'
import type { LedgerOverflowMenuItem } from '../interfaces'

/** Sheet-vs-Dropdown layout branch, open state, and the per-item disable
 *  rule. */
export default function useLedgerOverflowMenu() {
    const isPhone = useIsPhone()
    const [open, setOpen] = useState(false)

    const disabled = useCallback(
        (item: LedgerOverflowMenuItem) => item.disabled,
        [],
    )

    return { disabled, isPhone, open, setOpen }
}
