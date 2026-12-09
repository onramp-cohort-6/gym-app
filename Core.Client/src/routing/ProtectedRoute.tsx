import appConfig from '@/configs/app.config'
import { REDIRECT_URL_KEY } from '@/domain/constants/app.constant'
import { Navigate, Outlet, useLocation } from 'react-router'
import { useAuth } from '@/auth'
import { useMePolicy } from '@/hooks/useMePolicy'
import { useDashboardAccess } from '@/hooks/useDashboardAccess'

const { unAuthenticatedEntryPath } = appConfig

const ProtectedRoute = () => {
    const { authenticated, user } = useAuth()
    // S9: the policy says when the sign-in gate applies to this user (hint only; the API is the gate).
    const { mustVerifyEmail, setupRequired } = useMePolicy()
    const hasAccess = useDashboardAccess()
    const { pathname } = useLocation()

    const pathName = location.pathname

    const getPathName =
        pathName === '/' ? '' : `?${REDIRECT_URL_KEY}=${pathName}`

    if (!authenticated) {
        return (
            <Navigate
                replace
                to={`${unAuthenticatedEntryPath}${getPathName}`}
            />
        )
    }

    // The dashboard is for gym staff: a session without dashboard.access never renders a protected page, not even
    // for one frame (the check reads the token claims, no request). The no-access screen ends the session.
    if (!hasAccess) {
        return <Navigate replace to="/no-access" />
    }

    // Credentials rotation pending — the API rejects everything else anyway;
    // keep every protected page unreachable until the flag clears.
    if (user.mustChangeCredentials) {
        return <Navigate replace to="/force-change-credentials" />
    }

    // Password-only change pending (admin-created/reset account, or the
    // organisation requires a new password) — same idea, narrower gate.
    if (user.mustChangePassword) {
        return <Navigate replace to="/force-change-password" />
    }

    // Email verification pending (S9 sign-in gate): the API refuses everything else until it is done.
    if (mustVerifyEmail) {
        return <Navigate replace to="/verify-email" />
    }

    // First-run setup pending (platform admin only): finish the wizard before anything else.
    if (setupRequired && pathname !== '/setup') {
        return <Navigate replace to="/setup" />
    }

    return <Outlet />
}

export default ProtectedRoute
