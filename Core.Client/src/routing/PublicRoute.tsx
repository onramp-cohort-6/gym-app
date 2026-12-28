import { Navigate, Outlet, useLocation, matchPath } from 'react-router'
import appConfig from '@/configs/app.config'
import { useAuth } from '@/auth'

const { authenticatedEntryPath } = appConfig

// Accepting an invite has nothing to do with whoever else happens to already be logged in on
// this browser — bouncing an authenticated visitor straight to the dashboard (the normal
// "already signed in, skip the auth page" rule every other public route wants) would make the
// link a dead end for them. Every other public route keeps the redirect.
// /force-change-credentials sits in publicRoutes only to reuse the centered
// AuthLayout chrome — it needs an authenticated (but flagged) session, so it
// must not bounce signed-in visitors like /sign-in does.
const EXEMPT_FROM_REDIRECT = [
    '/invite/:token',
    '/force-change-credentials',
    '/force-change-password',
    '/verify-email',
    // The no-access screen ends the session itself; until that finishes the visitor still counts as signed in.
    '/no-access',
    // The app download page is for everyone, signed in or not.
    '/download',
]

const PublicRoute = () => {
    const { authenticated } = useAuth()
    const { pathname } = useLocation()

    const isExempt = EXEMPT_FROM_REDIRECT.some((pattern) =>
        matchPath(pattern, pathname),
    )

    return authenticated && !isExempt ? (
        <Navigate to={authenticatedEntryPath} />
    ) : (
        <Outlet />
    )
}

export default PublicRoute
