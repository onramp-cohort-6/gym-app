import { useEffect, useState } from 'react'
import {
    autoUpdate,
    flip,
    offset,
    shift,
    useClick,
    useDismiss,
    useFloating,
    useFocus,
    useHover,
    useInteractions,
    useRole,
} from '@floating-ui/react'

/** Hover/focus on real pointers; tap toggles on touch (hover is mouse-only
 *  so the first tap opens instead of flickering). Outside tap, Escape and
 *  any scroll close it; the trigger stays keyboard-reachable. */
export default function useLedgerInfoTip() {
    const [open, setOpen] = useState(false)
    const { refs, floatingStyles, context } = useFloating({
        open,
        onOpenChange: setOpen,
        placement: 'top',
        middleware: [offset(6), flip({ padding: 8 }), shift({ padding: 8 })],
        whileElementsMounted: autoUpdate,
    })
    const { getReferenceProps, getFloatingProps } = useInteractions([
        useHover(context, { mouseOnly: true, move: false }),
        useFocus(context),
        useClick(context),
        useDismiss(context),
        useRole(context, { role: 'tooltip' }),
    ])

    // Outside taps are covered by useDismiss; scrolling also dismisses (the
    // tip would otherwise float detached while the page moves).
    useEffect(() => {
        if (!open) return
        const close = () => setOpen(false)
        window.addEventListener('scroll', close, true)
        return () => window.removeEventListener('scroll', close, true)
    }, [open])

    return { open, refs, floatingStyles, getReferenceProps, getFloatingProps }
}
