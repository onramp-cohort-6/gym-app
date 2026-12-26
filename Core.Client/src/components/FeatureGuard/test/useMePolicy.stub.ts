// Stands in for @/hooks/useMePolicy in the harness. `?feature=on|off` picks the answer.
import { useSyncExternalStore } from 'react'

let ready = false
const listeners = new Set<() => void>()
setTimeout(() => {
    ready = true
    listeners.forEach((listener) => listener())
}, 600)

const subscribe = (listener: () => void) => {
    listeners.add(listener)
    return () => void listeners.delete(listener)
}
const enabled = new URLSearchParams(location.search).get('feature') === 'on'

export const useMePolicy = () => ({
    isReady: useSyncExternalStore(subscribe, () => ready),
    isFeatureEnabled: () => enabled,
})
