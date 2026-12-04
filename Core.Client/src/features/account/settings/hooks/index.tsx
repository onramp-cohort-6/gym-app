import { useState, useEffect, useCallback, useRef } from 'react'
import { mutate } from 'swr'
import { useSearchParams } from 'react-router'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { showFeatureAwareErrorToast as showErrorToast } from '@/utils/featureDisabled'
import { useMePolicy } from '@/hooks/useMePolicy'
import { UnprocessableEntityError } from '@/core'
import { useSessionUser } from '@/store/authStore'
import {
    apiGetAccountProfile,
    apiUpdateAccountProfile,
    apiUpdateAccountSecurity,
    apiGetNotificationSettings,
    apiUpdateNotificationSettings,
    apiGetBillingSettings,
    apiGetIntegrations,
    apiToggleIntegration,
    apiUpdateIntegrationSettings,
} from '@/infrastructure/api/accountApi'
import {
    apiUploadMyAvatar,
    apiDeleteMyAvatar,
    apiChangeEmail,
} from '@/infrastructure/api/userApi'
import {
    apiGetMySessions,
    apiRevokeSession,
    apiRevokeOtherSessions,
} from '@/infrastructure/api/sessionApi'
import {
    apiEnableMfa,
    apiConfirmMfa,
    apiDisableMfa,
    apiRegenerateRecoveryCodes,
    apiGetMfaStatus,
} from '@/infrastructure/api/mfaApi'
import type { MfaStatusDto } from '@/infrastructure/api/mfaApi'
import { isFeatureAvailable } from '@/configs/features.config'
import type { SettingsState, SettingsView } from '../interfaces'
import type {
    ProfileFormValues,
    NotificationSettings,
    SecurityFormValues,
    Integration,
    BillingSettings,
} from '@/domain/interfaces/IAccountSettings'
import type { ISession } from '@/domain/interfaces/ISession'
import {
    MFA_CHANNEL_OPTIONS,
    MFA_CHANNEL_TOTP,
} from '@/domain/constants/mfaChannel.constant'
import type { MfaChannelValue } from '@/domain/constants/mfaChannel.constant'

const SETTINGS_VIEWS: readonly SettingsView[] = [
    'profile',
    'security',
    'notification',
    'billing',
    'integration',
    'sessions',
    'mfa',
    'language',
    'workspaces',
    'connected',
]

const toSettingsView = (value: string | null): SettingsView =>
    SETTINGS_VIEWS.includes(value as SettingsView)
        ? (value as SettingsView)
        : 'profile'

export default function useSettingsState(): SettingsState {
    const setSessionUser = useSessionUser((state) => state.setUser)
    const avatarUrl = useSessionUser((state) => state.user.avatar) ?? null
    // Deep links (/account/settings?view=workspaces) land on that tab; an
    // absent or invalid ?view falls back to profile.
    const [searchParams] = useSearchParams()
    const [currentView, setCurrentView] = useState<SettingsView>(() =>
        toSettingsView(searchParams.get('view')),
    )

    // Same-route re-navigation while mounted (e.g. Users → "Manage members")
    // changes only the query string — catch that too.
    useEffect(() => {
        const view = searchParams.get('view')
        if (SETTINGS_VIEWS.includes(view as SettingsView)) {
            setCurrentView(view as SettingsView)
        }
    }, [searchParams])
    const [profile, setProfile] = useState<ProfileFormValues | null>(null)
    const [notificationSettings, setNotificationSettings] =
        useState<NotificationSettings | null>(null)
    const [billingSettings, setBillingSettings] =
        useState<BillingSettings | null>(null)
    const [integrations, setIntegrations] = useState<Integration[]>([])
    const [sessions, setSessions] = useState<ISession[]>([])
    const [isLoading, setIsLoading] = useState(false)
    const [isProfileSubmitting, setIsProfileSubmitting] = useState(false)
    const [isSecuritySubmitting, setIsSecuritySubmitting] = useState(false)
    const [isNotificationSubmitting, setIsNotificationSubmitting] =
        useState(false)
    const [isAvatarUploading, setIsAvatarUploading] = useState(false)
    const [isEmailSubmitting, setIsEmailSubmitting] = useState(false)
    const [isSessionsLoading, setIsSessionsLoading] = useState(false)
    const [revokingSessionId, setRevokingSessionId] = useState<string | null>(
        null,
    )
    const [isRevokingOthers, setIsRevokingOthers] = useState(false)
    const [isMfaBusy, setIsMfaBusy] = useState(false)
    const [mfaPendingChannel, setMfaPendingChannel] =
        useState<MfaChannelValue | null>(null)
    const [mfaProvisioningUri, setMfaProvisioningUri] = useState<string | null>(
        null,
    )
    const [mfaTotpSecret, setMfaTotpSecret] = useState<string | null>(null)
    const [mfaRecoveryCodes, setMfaRecoveryCodes] = useState<string[] | null>(
        null,
    )
    const [mfaStatus, setMfaStatus] = useState<MfaStatusDto | null>(null)

    // Which methods are on for this account (GET /account/mfa). Read only while the two-factor
    // tab is open, and again after every change.
    const refreshMfaStatus = useCallback(async () => {
        try {
            const res = await apiGetMfaStatus()
            if (res.data) setMfaStatus(res.data)
        } catch {
            // The status only decorates the list; the actions below still work without it.
        }
    }, [])

    useEffect(() => {
        if (currentView === 'mfa') void refreshMfaStatus()
    }, [currentView, refreshMfaStatus])

    // Only the profile loads on mount. Every other tab's data loads the first
    // time that tab is opened, so a user who never looks at notifications,
    // integrations (platform admin only) or sessions never pays for them, and one
    // endpoint being unavailable cannot stop the Profile tab from showing data.
    const loadProfile = useCallback(async () => {
        setIsLoading(true)
        try {
            await apiGetAccountProfile()
                .then((res) => setProfile(res.data ?? null))
                .catch((error) =>
                    showErrorToast(error, 'Unable to load profile'),
                )
        } finally {
            setIsLoading(false)
        }
    }, [])

    useEffect(() => {
        void loadProfile()
    }, [loadProfile])

    const loadedViews = useRef<Set<SettingsView>>(new Set())
    useEffect(() => {
        if (loadedViews.current.has(currentView)) return
        switch (currentView) {
            case 'notification':
                loadedViews.current.add(currentView)
                void apiGetNotificationSettings()
                    .then((res) => setNotificationSettings(res.data ?? null))
                    .catch(() => undefined)
                break
            case 'billing':
                // Billing is a coming-soon view — no call while it's flagged
                // off (the endpoint only returns stub data anyway).
                if (!isFeatureAvailable('billingPage')) return
                loadedViews.current.add(currentView)
                void apiGetBillingSettings()
                    .then((res) => setBillingSettings(res.data ?? null))
                    .catch(() => undefined)
                break
            case 'integration':
                loadedViews.current.add(currentView)
                void apiGetIntegrations()
                    .then((res) => setIntegrations(res.data ?? []))
                    .catch(() => undefined)
                break
            case 'sessions':
                loadedViews.current.add(currentView)
                setIsSessionsLoading(true)
                void apiGetMySessions()
                    .then((res) => setSessions(res.data ?? []))
                    .catch((error) =>
                        showErrorToast(error, 'Unable to load sessions'),
                    )
                    .finally(() => setIsSessionsLoading(false))
                break
        }
    }, [currentView])

    const handleProfileSubmit = async (values: ProfileFormValues) => {
        setIsProfileSubmitting(true)
        try {
            await apiUpdateAccountProfile(values)
            setProfile(values)
            // Keep the header dropdown's name in sync without waiting for
            // the next sign-in/page-reload to re-fetch it.
            if (values.firstName) setSessionUser({ userName: values.firstName })
            toast.push(
                <Notification title="Profile updated" type="success" />,
                { placement: 'top-center' },
            )
        } catch (error) {
            showErrorToast(error, 'Unable to update profile')
        } finally {
            setIsProfileSubmitting(false)
        }
    }

    const handleSecuritySubmit = async (values: SecurityFormValues) => {
        setIsSecuritySubmitting(true)
        try {
            await apiUpdateAccountSecurity(values)
            toast.push(
                <Notification title="Password updated" type="success" />,
                { placement: 'top-center' },
            )
        } catch (error) {
            // 422 field errors (password policy rules) render inline in the
            // section — rethrow so it can map them; everything else toasts.
            if (error instanceof UnprocessableEntityError) throw error
            showErrorToast(error, 'Unable to update password')
        } finally {
            setIsSecuritySubmitting(false)
        }
    }

    const handleNotificationSubmit = async (values: NotificationSettings) => {
        setIsNotificationSubmitting(true)
        try {
            await apiUpdateNotificationSettings(values)
            setNotificationSettings(values)
            toast.push(
                <Notification title="Notifications updated" type="success" />,
                { placement: 'top-center' },
            )
        } catch (error) {
            showErrorToast(error, 'Unable to update notification settings')
        } finally {
            setIsNotificationSubmitting(false)
        }
    }

    const handleToggleIntegration = async (id: string, isEnabled: boolean) => {
        try {
            const res = await apiToggleIntegration(id, isEnabled)
            if (res.data) {
                const updated = res.data
                setIntegrations((prev) =>
                    prev.map((i) => (i.id === id ? updated : i)),
                )
            }
        } catch (error) {
            showErrorToast(error, 'Unable to update integration')
        }
    }

    const handleUpdateIntegrationSettings = async (
        id: string,
        settings: Record<string, string>,
        secret?: string,
    ) => {
        const res = await apiUpdateIntegrationSettings(id, settings, secret)
        if (res.data) {
            const updated = res.data
            setIntegrations((prev) =>
                prev.map((i) => (i.id === id ? updated : i)),
            )
            // An integration change can switch a delivery service on or off: refresh the policy so
            // the features that depend on it (test email, invites) appear without a reload.
            void mutate((key) => Array.isArray(key) && key[0] === 'me-policy')
        }
        toast.push(
            <Notification title="Integration settings saved" type="success" />,
            { placement: 'top-center' },
        )
    }

    const handleUploadAvatar = async (file: File) => {
        setIsAvatarUploading(true)
        try {
            const res = await apiUploadMyAvatar(file)
            if (res.data) setSessionUser({ avatar: res.data })
            toast.push(<Notification title="Photo updated" type="success" />, {
                placement: 'top-center',
            })
        } catch (error) {
            showErrorToast(error, 'Unable to upload photo')
        } finally {
            setIsAvatarUploading(false)
        }
    }

    const handleDeleteAvatar = async () => {
        setIsAvatarUploading(true)
        try {
            await apiDeleteMyAvatar()
            setSessionUser({ avatar: null })
            toast.push(<Notification title="Photo removed" type="success" />, {
                placement: 'top-center',
            })
        } catch (error) {
            showErrorToast(error, 'Unable to remove photo')
        } finally {
            setIsAvatarUploading(false)
        }
    }

    const handleChangeEmail = async (values: {
        newEmail: string
        password: string
    }) => {
        setIsEmailSubmitting(true)
        try {
            await apiChangeEmail(values)
            setSessionUser({ email: values.newEmail })
            setProfile((prev) =>
                prev ? { ...prev, email: values.newEmail } : prev,
            )
            toast.push(<Notification title="Email updated" type="success" />, {
                placement: 'top-center',
            })
        } catch (error) {
            showErrorToast(error, 'Unable to update email')
            throw error
        } finally {
            setIsEmailSubmitting(false)
        }
    }

    const handleRevokeSession = async (sessionId: string) => {
        setRevokingSessionId(sessionId)
        try {
            await apiRevokeSession(sessionId)
            setSessions((prev) => prev.filter((s) => s.sessionId !== sessionId))
            toast.push(
                <Notification title="Session revoked" type="success" />,
                { placement: 'top-center' },
            )
        } catch (error) {
            showErrorToast(error, 'Unable to revoke session')
        } finally {
            setRevokingSessionId(null)
        }
    }

    const handleRevokeOtherSessions = async () => {
        setIsRevokingOthers(true)
        try {
            await apiRevokeOtherSessions()
            setSessions((prev) => prev.filter((s) => s.isCurrentSession))
            toast.push(
                <Notification title="Other sessions revoked" type="success" />,
                { placement: 'top-center' },
            )
        } catch (error) {
            showErrorToast(error, 'Unable to revoke other sessions')
        } finally {
            setIsRevokingOthers(false)
        }
    }

    const handleEnableMfa = async (channel: MfaChannelValue) => {
        setIsMfaBusy(true)
        try {
            const res = await apiEnableMfa(channel)
            if (res.data?.requiresConfirmation) {
                setMfaPendingChannel(channel)
                setMfaProvisioningUri(res.data.provisioningUri ?? null)
                setMfaTotpSecret(res.data.secret ?? null)
            } else {
                // Email/Push activate immediately — no confirm step. When it was the first
                // method, the backend hands the recovery codes over right here.
                if (res.data?.recoveryCodes?.length) {
                    setMfaRecoveryCodes(res.data.recoveryCodes)
                } else {
                    toast.push(
                        <Notification
                            title="Two-factor method enabled"
                            type="success"
                        />,
                        { placement: 'top-center' },
                    )
                }
                void refreshMfaStatus()
            }
        } catch (error) {
            showErrorToast(error, 'Unable to enable this method')
        } finally {
            setIsMfaBusy(false)
        }
    }

    const handleConfirmMfa = async (channel: MfaChannelValue, code: string) => {
        setIsMfaBusy(true)
        try {
            const res = await apiConfirmMfa(channel, code)
            setMfaPendingChannel(null)
            setMfaProvisioningUri(null)
            setMfaTotpSecret(null)
            void refreshMfaStatus()
            if (res.data?.recoveryCodes?.length) {
                setMfaRecoveryCodes(res.data.recoveryCodes)
            } else {
                toast.push(
                    <Notification
                        title="Two-factor method enabled"
                        type="success"
                    />,
                    { placement: 'top-center' },
                )
            }
        } catch (error) {
            showErrorToast(error, 'Unable to confirm this method')
        } finally {
            setIsMfaBusy(false)
        }
    }

    const handleCancelMfaEnrollment = () => {
        setMfaPendingChannel(null)
        setMfaProvisioningUri(null)
        setMfaTotpSecret(null)
    }

    const handleDisableMfa = async (
        channel: MfaChannelValue,
        password?: string,
        code?: string,
    ) => {
        setIsMfaBusy(true)
        try {
            await apiDisableMfa(channel, password, code)
            void refreshMfaStatus()
            toast.push(
                <Notification
                    title="Two-factor method disabled"
                    type="success"
                />,
                { placement: 'top-center' },
            )
        } catch (error) {
            showErrorToast(error, 'Unable to disable this method')
            throw error
        } finally {
            setIsMfaBusy(false)
        }
    }

    const handleRegenerateRecoveryCodes = async (
        password?: string,
        totpCode?: string,
    ) => {
        setIsMfaBusy(true)
        try {
            const res = await apiRegenerateRecoveryCodes(password, totpCode)
            if (res.data?.recoveryCodes)
                setMfaRecoveryCodes(res.data.recoveryCodes)
            void refreshMfaStatus()
        } catch (error) {
            showErrorToast(error, 'Unable to regenerate recovery codes')
            throw error
        } finally {
            setIsMfaBusy(false)
        }
    }

    const handleDismissRecoveryCodes = () => setMfaRecoveryCodes(null)

    // What the backend says is usable right now. Fail closed: until a policy has arrived only Totp
    // is offered (it needs no service) and no channel is labelled "unavailable" yet.
    const policy = useMePolicy()
    const mfaOfferedChannels: MfaChannelValue[] = policy.isReady
        ? policy.mfaChannels
        : [MFA_CHANNEL_TOTP]
    const mfaUnavailableChannels: MfaChannelValue[] = policy.isReady
        ? MFA_CHANNEL_OPTIONS.map((o) => o.value).filter(
              (value) => !policy.mfaChannels.includes(value),
          )
        : []
    const emailNotificationsAvailable = policy.isFeatureAvailable(
        'notificationEmailChannel',
    )
    const canSendTestEmail = policy.isEnabled('sendTestEmail')

    return {
        currentView,
        setCurrentView,
        profile,
        notificationSettings,
        billingSettings,
        integrations,
        isLoading,
        isProfileSubmitting,
        isSecuritySubmitting,
        isNotificationSubmitting,
        handleProfileSubmit,
        handleSecuritySubmit,
        handleNotificationSubmit,
        handleToggleIntegration,
        handleUpdateIntegrationSettings,
        avatarUrl,
        isAvatarUploading,
        handleUploadAvatar,
        handleDeleteAvatar,
        isEmailSubmitting,
        handleChangeEmail,
        sessions,
        isSessionsLoading,
        revokingSessionId,
        isRevokingOthers,
        handleRevokeSession,
        handleRevokeOtherSessions,
        isMfaBusy,
        mfaPendingChannel,
        mfaProvisioningUri,
        mfaTotpSecret,
        mfaRecoveryCodes,
        mfaStatus,
        handleEnableMfa,
        handleConfirmMfa,
        handleCancelMfaEnrollment,
        handleDisableMfa,
        handleRegenerateRecoveryCodes,
        handleDismissRecoveryCodes,
        mfaOfferedChannels,
        mfaUnavailableChannels,
        mfaChannelRetiring: policy.mfaChannelRetiring,
        emailNotificationsAvailable,
        canSendTestEmail,
    }
}
