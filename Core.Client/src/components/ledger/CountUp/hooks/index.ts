import { useEffect, useRef, useState } from 'react'

const easeOutCubic = (t: number) => 1 - Math.pow(1 - t, 3)

export function prefersReducedMotion(): boolean {
    return (
        typeof window !== 'undefined' &&
        typeof window.matchMedia === 'function' &&
        window.matchMedia('(prefers-reduced-motion: reduce)').matches
    )
}

/** Animates from the value currently shown to `target` (so a period or
 *  currency change counts from the old number, not from 0). First mount counts
 *  up from 0. Returns `target` immediately under prefers-reduced-motion. */
export function useCountUp(target: number, durationMs = 700): number {
    const reduced = prefersReducedMotion()
    const [value, setValue] = useState(0)
    const shownRef = useRef(0)

    useEffect(() => {
        if (reduced || !Number.isFinite(target)) return
        const from = shownRef.current
        if (from === target) return
        const startedAt = performance.now()
        let frame = 0
        const tick = (now: number) => {
            const progress = Math.min(1, (now - startedAt) / durationMs)
            const next =
                progress >= 1
                    ? target
                    : from + (target - from) * easeOutCubic(progress)
            shownRef.current = next
            setValue(next)
            if (progress < 1) frame = requestAnimationFrame(tick)
        }
        frame = requestAnimationFrame(tick)
        return () => cancelAnimationFrame(frame)
    }, [target, durationMs, reduced])

    return reduced || !Number.isFinite(target) ? target : value
}
