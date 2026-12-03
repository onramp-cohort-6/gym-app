import type {
    ProfileFormValues,
    NotificationSettings,
    BillingSettings,
    Integration,
} from '@/domain/interfaces/IAccountSettings'
import type { ISession } from '@/domain/interfaces/ISession'
import type { MfaChannelValue } from '@/domain/constants/mfaChannel.constant'
import type { MfaStatusDto } from '@/infrastructure/api/mfaApi'

export type SettingsView =
    | 'profile'
    | 'security'
    | 'notification'
    | 'billing'
    | 'integration'
    | 'sessions'
    | 'mfa'
    | 'language'
    | 'workspaces'
    | 'connected'
    | 'pushDevices'

export interface SettingsState {
    currentView: SettingsView
    setCurrentView: (view: SettingsView) => void
    profile: ProfileFormValues | null
    notificationSettings: NotificationSettings | null
    billingSettings: BillingSettings | null
    integrations: Integration[]
    isLoading: boolean
    isProfileSubmitting: boolean
    isSecuritySubmitting: boolean
    isNotificationSubmitting: boolean
    handleProfileSubmit: (values: ProfileFormValues) => Promise<void>
    handleSecuritySubmit: (values: {
        currentPassword: string
        newPassword: string
        confirmNewPassword: string
    }) => Promise<void>
    handleNotificationSubmit: (values: NotificationSettings) => Promise<void>
    handleToggleIntegration: (id: string, isEnabled: boolean) => Promise<void>
    handleUpdateIntegrationSettings: (
        id: string,
        settings: Record<string, string>,
        secret?: string,
    ) => Promise<void>

    // Avatar (uploaded via the Profile tab, backed by /users/me/avatar)
    avatarUrl: string | null
    isAvatarUploading: boolean
    handleUploadAvatar: (file: File) => Promise<void>
    handleDeleteAvatar: () => Promise<void>

    // Change email (Security tab, backed by PUT /users/me/email — a separate,
    // password-confirmed endpoint from the profile update)
    isEmailSubmitting: boolean
    handleChangeEmail: (values: {
        newEmail: string
        password: string
    }) => Promise<void>

    // Sessions tab
    sessions: ISession[]
    isSessionsLoading: boolean
    revokingSessionId: string | null
    isRevokingOthers: boolean
    handleRevokeSession: (sessionId: string) => Promise<void>
    handleRevokeOtherSessions: () => Promise<void>

    // Two-factor authentication tab
    isMfaBusy: boolean
    mfaPendingChannel: MfaChannelValue | null
    mfaProvisioningUri: string | null
    mfaTotpSecret: string | null
    mfaRecoveryCodes: string[] | null
    /** Which methods are on for this account (GET /account/mfa); null until it has loaded. */
    mfaStatus: MfaStatusDto | null
    handleEnableMfa: (channel: MfaChannelValue) => Promise<void>
    handleConfirmMfa: (channel: MfaChannelValue, code: string) => Promise<void>
    handleCancelMfaEnrollment: () => void
    handleDisableMfa: (
        channel: MfaChannelValue,
        password?: string,
        code?: string,
    ) => Promise<void>
    handleRegenerateRecoveryCodes: (
        password?: string,
        totpCode?: string,
    ) => Promise<void>
    handleDismissRecoveryCodes: () => void

    // What the backend currently allows (GET /me/policy) — a UI hint, the API gate is the truth
    mfaOfferedChannels: MfaChannelValue[]
    mfaUnavailableChannels: MfaChannelValue[]
    /** The channel the platform admin is retiring and when it stops working (banner), or null. */
    mfaChannelRetiring: { channel: MfaChannelValue; deadline: string } | null
    emailNotificationsAvailable: boolean
    canSendTestEmail: boolean
}

export interface SettingsMenuProps {
    currentView: SettingsView
    onChangeView: (view: SettingsView) => void
}

export interface ProfileSectionProps {
    profile: ProfileFormValues | null
    isSubmitting: boolean
    onSubmit: (values: ProfileFormValues) => Promise<void>
    avatarUrl: string | null
    isAvatarUploading: boolean
    onUploadAvatar: (file: File) => Promise<void>
    onDeleteAvatar: () => Promise<void>
}

export interface SecuritySectionProps {
    isSubmitting: boolean
    onSubmit: (values: {
        currentPassword: string
        newPassword: string
        confirmNewPassword: string
    }) => Promise<void>
    currentEmail: string | null
    isEmailSubmitting: boolean
    onChangeEmail: (values: {
        newEmail: string
        password: string
    }) => Promise<void>
}

export interface NotificationSectionProps {
    settings: NotificationSettings | null
    isSubmitting: boolean
    onSubmit: (values: NotificationSettings) => Promise<void>
    /** Hide the email-notification preferences while email delivery isn't active. */
    emailNotificationsAvailable: boolean
}

export interface BillingSectionProps {
    settings: BillingSettings | null
}

export interface IntegrationSectionProps {
    integrations: Integration[]
    onToggle: (id: string, isEnabled: boolean) => Promise<void>
    onUpdateSettings: (
        id: string,
        settings: Record<string, string>,
        secret?: string,
    ) => Promise<void>
    /** The policy's `sendTestEmail` capability — hides the test-email panel while email isn't active. */
    canSendTestEmail: boolean
}

export interface SessionsSectionProps {
    sessions: ISession[]
    isLoading: boolean
    revokingSessionId: string | null
    isRevokingOthers: boolean
    onRevoke: (sessionId: string) => Promise<void>
    onRevokeOthers: () => Promise<void>
}

export interface RecoveryCodesPanelProps {
    codes: string[]
    onDismiss: () => void
}

export interface MfaSectionProps {
    isBusy: boolean
    pendingChannel: MfaChannelValue | null
    provisioningUri: string | null
    totpSecret: string | null
    recoveryCodes: string[] | null
    status: MfaStatusDto | null
    onEnable: (channel: MfaChannelValue) => Promise<void>
    onConfirm: (channel: MfaChannelValue, code: string) => Promise<void>
    onCancelEnrollment: () => void
    onDisable: (
        channel: MfaChannelValue,
        password?: string,
        code?: string,
    ) => Promise<void>
    onRegenerateRecoveryCodes: (
        password?: string,
        totpCode?: string,
    ) => Promise<void>
    onDismissRecoveryCodes: () => void
    /** Channels the enable list may offer (the policy's `mfaChannels`; Totp only until it loads). */
    offeredChannels: MfaChannelValue[]
    /** Channels not offered right now — still listed under "Disable a Method" so they can be turned off. */
    unavailableChannels: MfaChannelValue[]
    retiringChannel: { channel: MfaChannelValue; deadline: string } | null
}
