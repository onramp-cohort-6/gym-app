import { useCallback, useState } from 'react'
import { NotImplementedError } from '@/core'

/**
 * Remembers that a gym route answered "not implemented" (a server stub outside development), so the page can
 * say so instead of showing an empty list.
 */
export default function useUnavailable() {
    const [unavailable, setUnavailable] = useState(false)
    const track = useCallback(async <T>(request: Promise<T>): Promise<T> => {
        try {
            return await request
        } catch (error) {
            if (error instanceof NotImplementedError) setUnavailable(true)
            throw error
        }
    }, [])
    return { unavailable, track }
}
