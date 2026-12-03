import { useSyncExternalStore } from 'react'

const QUERY = '(max-width: 767.98px)'

const subscribe = (onChange: () => void) => {
    if (
        typeof window === 'undefined' ||
        typeof window.matchMedia !== 'function'
    ) {
        return () => undefined
    }
    const mql = window.matchMedia(QUERY)
    mql.addEventListener('change', onChange)
    return () => mql.removeEventListener('change', onChange)
}

const getSnapshot = () =>
    typeof window !== 'undefined' &&
    typeof window.matchMedia === 'function' &&
    window.matchMedia(QUERY).matches

/** True while the viewport is phone-sized (below Tailwind `md`, 768px).
 *  SSR-safe (server snapshot is `false`) and live — re-renders on resize. Use
 *  only when the component tree differs; prefer CSS classes for layout-only
 *  differences. */
export default function useIsPhone(): boolean {
    return useSyncExternalStore(subscribe, getSnapshot, () => false)
}
