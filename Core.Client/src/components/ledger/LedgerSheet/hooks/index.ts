import { useCallback } from 'react'
import type { FocusEvent } from 'react'
import useIsPhone from '@/hooks/useIsPhone'

/** Sheet/drawer mode — the component renders a bottom sheet under `md`,
 *  a side drawer at `md`+. */
export default function useLedgerSheet() {
    const isPhone = useIsPhone()

    // When the keyboard opens it covers the bottom of the sheet — pull the
    // focused field up to the middle of the scrolling body. The delay lets
    // the keyboard animation settle before measuring.
    const scrollFocusedIntoView = useCallback((e: FocusEvent) => {
        const el = e.target as HTMLElement
        if (!/^(INPUT|TEXTAREA|SELECT)$/.test(el.tagName)) return
        window.setTimeout(
            () => el.scrollIntoView({ block: 'center', behavior: 'smooth' }),
            300,
        )
    }, [])

    return { isPhone, scrollFocusedIntoView }
}
