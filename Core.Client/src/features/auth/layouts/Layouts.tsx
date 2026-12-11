import { Suspense } from 'react'
import PushForeground from '@/components/PushForeground'
import SupportSessionBanner from '@/components/SupportSessionBanner'
import Loading from '@/kit/shared/Loading'
import type { CommonProps } from '@/kit/types/common'
import { useAuth } from '@/auth'
import { useMePolicy } from '@/hooks/useMePolicy'
import { useDashboardAccess } from '@/hooks/useDashboardAccess'
import { useThemeStore } from '@/store/themeStore'
import PostLoginLayout from './PostLoginLayout'
import PreLoginLayout from './PreLoginLayout'

const Layout = ({ children }: CommonProps) => {
    const layoutType = useThemeStore((state) => state.layout.type)

    const { authenticated, user } = useAuth()
    const { mustVerifyEmail } = useMePolicy()
    const hasAccess = useDashboardAccess()

    // A session flagged must_change_credentials still counts as authenticated
    // (it holds a real token) but the backend rejects every call except the
    // credentials rotation — mounting PostLoginLayout would fire the theme
    // sync, notification fetches and the SignalR hub into a wall of 403s.
    // Give it the pre-login chrome (AuthLayout) instead until
    // completeCredentialsChange() clears the flag and this flips back. A session without dashboard.access gets the
    // pre-login chrome too, so the dashboard shell never mounts (and fires no request) before it is signed out.
    return (
        <Suspense
            fallback={
                <div className="flex flex-auto flex-col h-[100vh]">
                    <Loading loading={true} />
                </div>
            }
        >
            {authenticated &&
            hasAccess &&
            !user.mustChangeCredentials &&
            !user.mustChangePassword &&
            !mustVerifyEmail ? (
                <>
                    <SupportSessionBanner />
                    <PushForeground />
                    <PostLoginLayout layoutType={layoutType}>
                        {children}
                    </PostLoginLayout>
                </>
            ) : (
                <PreLoginLayout>{children}</PreLoginLayout>
            )}
        </Suspense>
    )
}

export default Layout
