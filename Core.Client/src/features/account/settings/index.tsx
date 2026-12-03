import useSettingsState from './hooks'
import SettingsMenu from './sections/SettingsMenu'
import SettingsMobileMenu from './sections/SettingsMobileMenu'
import ProfileSection from './sections/Profile'
import SecuritySection from './sections/Security'
import MfaSection from './sections/Mfa'
import SessionsSection from './sections/Sessions'
import NotificationSection from './sections/Notification'
import BillingSection from './sections/Billing'
import IntegrationSection from './sections/Integration'
import LanguageSection from './sections/Language'
import ConnectedAccountsSection from './sections/ConnectedAccounts'
import PushDevicesSection from './sections/PushDevices'
import WorkspacesSection from './sections/Workspaces'
import Loading from '@/kit/shared/Loading'
import Container from '@/kit/shared/Container'
import { isFeatureAvailable } from '@/configs/features.config'
import { ComingSoonNotice } from '@/components/ComingSoon'

const Settings = () => {
    const state = useSettingsState()

    const renderContent = () => {
        switch (state.currentView) {
            case 'profile':
                return (
                    <ProfileSection
                        profile={state.profile}
                        isSubmitting={state.isProfileSubmitting}
                        avatarUrl={state.avatarUrl}
                        isAvatarUploading={state.isAvatarUploading}
                        onSubmit={state.handleProfileSubmit}
                        onUploadAvatar={state.handleUploadAvatar}
                        onDeleteAvatar={state.handleDeleteAvatar}
                    />
                )
            case 'security':
                return (
                    <SecuritySection
                        isSubmitting={state.isSecuritySubmitting}
                        currentEmail={state.profile?.email ?? null}
                        isEmailSubmitting={state.isEmailSubmitting}
                        onSubmit={state.handleSecuritySubmit}
                        onChangeEmail={state.handleChangeEmail}
                    />
                )
            case 'mfa':
                return (
                    <MfaSection
                        isBusy={state.isMfaBusy}
                        pendingChannel={state.mfaPendingChannel}
                        provisioningUri={state.mfaProvisioningUri}
                        totpSecret={state.mfaTotpSecret}
                        recoveryCodes={state.mfaRecoveryCodes}
                        status={state.mfaStatus}
                        offeredChannels={state.mfaOfferedChannels}
                        unavailableChannels={state.mfaUnavailableChannels}
                        retiringChannel={state.mfaChannelRetiring}
                        onEnable={state.handleEnableMfa}
                        onConfirm={state.handleConfirmMfa}
                        onCancelEnrollment={state.handleCancelMfaEnrollment}
                        onDisable={state.handleDisableMfa}
                        onRegenerateRecoveryCodes={
                            state.handleRegenerateRecoveryCodes
                        }
                        onDismissRecoveryCodes={
                            state.handleDismissRecoveryCodes
                        }
                    />
                )
            case 'sessions':
                return (
                    <SessionsSection
                        sessions={state.sessions}
                        isLoading={state.isSessionsLoading}
                        revokingSessionId={state.revokingSessionId}
                        isRevokingOthers={state.isRevokingOthers}
                        onRevoke={state.handleRevokeSession}
                        onRevokeOthers={state.handleRevokeOtherSessions}
                    />
                )
            case 'notification':
                return (
                    <NotificationSection
                        settings={state.notificationSettings}
                        isSubmitting={state.isNotificationSubmitting}
                        emailNotificationsAvailable={
                            state.emailNotificationsAvailable
                        }
                        onSubmit={state.handleNotificationSubmit}
                    />
                )
            case 'billing':
                return isFeatureAvailable('billingPage') ? (
                    <BillingSection settings={state.billingSettings} />
                ) : (
                    <ComingSoonNotice feature="billingPage" title="Billing" />
                )
            case 'integration':
                return (
                    <IntegrationSection
                        integrations={state.integrations}
                        canSendTestEmail={state.canSendTestEmail}
                        onToggle={state.handleToggleIntegration}
                        onUpdateSettings={state.handleUpdateIntegrationSettings}
                    />
                )
            case 'connected':
                return <ConnectedAccountsSection />
            case 'pushDevices':
                return <PushDevicesSection />
            case 'workspaces':
                return <WorkspacesSection />
            case 'language':
                return <LanguageSection />
        }
    }

    return (
        <Loading loading={state.isLoading}>
            {/*
              This route is `pageContainerType: 'gutterless'` (the settings layout owns its own
              spacing), so without explicit horizontal padding here this page's content — and
              its own inner sidebar — sits flush against the main app SideNav with zero gap
              between the two. `px-4`/`md:px-6` gives them the same breathing room every other
              gutter'd page gets.
            */}
            <Container className="py-6 px-4 md:px-6">
                <div className="md:hidden mb-4">
                    <SettingsMobileMenu
                        currentView={state.currentView}
                        onChangeView={state.setCurrentView}
                    />
                </div>
                <div className="flex gap-6">
                    <div className="hidden md:block w-64 shrink-0">
                        <SettingsMenu
                            currentView={state.currentView}
                            onChangeView={state.setCurrentView}
                        />
                    </div>
                    <div className="flex-1 min-w-0">{renderContent()}</div>
                </div>
            </Container>
        </Loading>
    )
}

export default Settings
