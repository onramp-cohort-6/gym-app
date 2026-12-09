import { useEffect, useRef } from 'react'
import { useNavigate } from 'react-router'
import { useAuth } from '@/auth'
import type { NoAccessState } from '../interfaces'

/**
 * The no-access screen. A session that reaches it holds no dashboard.access, so the stored session is cleared:
 * the server logout drops the refresh cookie, then the token, the persisted user and the scoped caches go.
 * It runs once per mount (StrictMode safe) and the screen shows the same message before, during and after.
 */
export function useNoAccess(): NoAccessState {
    const { authenticated, signOutInPlace } = useAuth()
    const navigate = useNavigate()
    const started = useRef(false)

    useEffect(() => {
        if (authenticated && !started.current) {
            started.current = true
            void signOutInPlace()
        }
    }, [authenticated, signOutInPlace])

    return {
        isSigningOut: authenticated,
        signInAgain: () => navigate('/sign-in', { replace: true }),
    }
}
