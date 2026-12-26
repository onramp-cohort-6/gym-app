import { lazy } from 'react'
import type { Routes } from '@/kit/types/routes'

const authRoute: Routes = [
    {
        key: 'signIn',
        path: `/sign-in`,
        component: lazy(() => import('@/features/auth/SignIn')),
        authority: [],
    },
    {
        key: 'signUp',
        path: `/sign-up`,
        // The website has no sign-up (M1.20-D): an old link goes to sign-in.
        component: lazy(() => import('@/components/RedirectToSignIn')),
        authority: [],
    },
    {
        key: 'forgotPassword',
        path: `/forgot-password`,
        component: lazy(() => import('@/features/auth/ForgotPassword')),
        authority: [],
    },
    {
        key: 'resetPassword',
        path: `/reset-password`,
        component: lazy(() => import('@/features/auth/ResetPassword')),
        authority: [],
    },
    {
        key: 'otpVerification',
        path: `/otp-verification`,
        component: lazy(() => import('@/features/auth/OtpVerification')),
        authority: [],
    },
    {
        key: 'mfaVerify',
        path: `/mfa-verify`,
        component: lazy(() => import('@/features/auth/MfaVerify')),
        authority: [],
    },
    {
        key: 'mfaReset',
        path: `/mfa-reset`,
        component: lazy(() => import('@/features/auth/MfaReset')),
        authority: [],
    },
    {
        key: 'mfaResetCancel',
        path: `/mfa-reset/cancel`,
        component: lazy(() => import('@/features/auth/MfaResetCancel')),
        authority: [],
    },
    {
        key: 'acceptInvite',
        path: `/invite/:token`,
        component: lazy(() => import('@/features/auth/AcceptInvite')),
        authority: [],
    },
    {
        key: 'forceChangeCredentials',
        path: `/force-change-credentials`,
        component: lazy(() => import('@/features/auth/ForceChangeCredentials')),
        authority: [],
    },
    {
        key: 'verifyEmail',
        path: `/verify-email`,
        component: lazy(() => import('@/features/auth/VerifyEmail')),
        authority: [],
    },
    {
        key: 'noAccess',
        path: `/no-access`,
        component: lazy(() => import('@/features/auth/NoAccess')),
        authority: [],
    },
    {
        key: 'forceChangePassword',
        path: `/force-change-password`,
        component: lazy(() => import('@/features/auth/ForceChangePassword')),
        authority: [],
    },
]

export default authRoute
