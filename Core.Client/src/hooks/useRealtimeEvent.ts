import { useEffect, useRef } from 'react'
import { onRealtimeEvent } from '@/hooks/realtimeEvents'
import type { RealtimeEventName, RealtimeEvents } from '@/hooks/realtimeEvents'

/**
 * Runs the handler for a live event while the component is mounted. It shares
 * the one hub connection the signed-in header opens (`useNotificationHub`), so
 * a page never opens its own. Pages with live data also handle `reconnected`.
 */
export function useRealtimeEvent<K extends RealtimeEventName>(
    name: K,
    handler: (payload: RealtimeEvents[K]) => void,
): void {
    const handlerRef = useRef(handler)
    useEffect(() => {
        handlerRef.current = handler
    })

    useEffect(
        () => onRealtimeEvent(name, (payload) => handlerRef.current(payload)),
        [name],
    )
}
