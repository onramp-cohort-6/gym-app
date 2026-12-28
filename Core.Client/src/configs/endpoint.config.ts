export const apiPrefix = '/api'

const endpointConfig = {
    // Auth
    signIn: '/auth/login',
    signOut: '/auth/logout',
    signUp: '/auth/register',
    refreshToken: '/auth/refresh',
    forgotPassword: '/auth/forgot-password',
    resetPassword: '/auth/reset-password',
    // Google sign-in (Phase 9): the ID token from Google Identity Services
    signInWithGoogle: '/auth/external/google',

    // Email verification (S9, signed-in; reachable while the sign-in gate is on)
    emailVerify: '/account/email/verify',
    emailResendVerification: '/account/email/resend-verification',
    emailCorrect: '/account/email/correct',

    // Platform admin / support users: email verification override (S9)
    platformUserEmail: (userId: string) => `/platform/users/${userId}/email`,

    // Workspace switching (Phase 19)
    myWorkspaces: '/auth/my-workspaces',
    switchWorkspace: '/auth/switch-workspace',

    // MFA challenge (pre-auth, presented a challenge token instead of a session)
    mfaSendCode: '/auth/mfa/send-code',
    mfaVerify: '/auth/mfa/verify',
    // Delayed self-service MFA reset by email (Phase 8, lost-device path 2): public, no sign-in
    mfaResetRequest: '/auth/mfa/reset/request',
    mfaResetStatus: '/auth/mfa/reset/status',
    mfaResetCancel: '/auth/mfa/reset/cancel',

    // App settings (feature-flag-ish flags read on boot — GET /settings)
    appSettings: '/settings',

    // Public contact details for the download page
    publicContact: '/public/contact',

    // What the signed-in user can use right now (capabilities + MFA channels) — GET /me/policy
    mePolicy: '/me/policy',

    // Platform admin (S7): MFA channel switches
    platformFeatures: '/platform/features',
    platformFeature: (key: string) => `/platform/features/${key}`,
    platformWorkspaceFeatures: (workspaceId: string) =>
        `/platform/workspaces/${workspaceId}/features`,
    platformWorkspaceFeature: (workspaceId: string, key: string) =>
        `/platform/workspaces/${workspaceId}/features/${key}`,
    workspaceMemberFeatures: (workspaceId: string, userId: string) =>
        `/workspaces/${workspaceId}/members/${userId}/features`,
    workspaceMemberFeature: (
        workspaceId: string,
        userId: string,
        key: string,
    ) => `/workspaces/${workspaceId}/members/${userId}/features/${key}`,
    platformSetup: '/platform/setup',
    platformSetupComplete: '/platform/setup/complete',
    platformMfaChannels: '/platform/mfa/channels',
    platformMfaChannelImpact: (channel: number) =>
        `/platform/mfa/channels/${channel}/impact`,
    platformMfaChannel: (channel: number) =>
        `/platform/mfa/channels/${channel}`,

    // Platform admin / support users (S6): support sessions
    platformRevokeAllSessions: '/platform/sessions/revoke-all',
    platformSupportSessions: '/platform/support-sessions',
    platformSupportSessionsEnd: '/platform/support-sessions/end',
    platformAssistants: '/platform/assistants',
    platformAssistantGrants: (userId: string) =>
        `/platform/assistants/${userId}/grants`,
    workspaceAllowedDomains: (workspaceId: string) =>
        `/workspaces/${workspaceId}/allowed-domains`,
    workspaceFlaggedMembers: (workspaceId: string) =>
        `/workspaces/${workspaceId}/flagged-members`,

    // Users
    users: '/users',
    userById: (id: string) => `/users/${id}`,
    userResetPassword: (id: string) => `/users/${id}/reset-password`,
    userRestore: (id: string) => `/users/${id}/restore`,
    usersBulkDelete: '/users/bulk-delete',
    myAvatar: '/users/me/avatar',
    userAvatar: (id: string) => `/users/${id}/avatar`,
    myEmail: '/users/me/email',

    // Gym AI usage (M11.10)
    aiUsage: '/ai-usage',

    // Roles
    roles: '/roles',
    roleById: (id: string) => `/roles/${id}`,
    rolePermissions: (id: string) => `/roles/${id}/permissions`,

    // Permissions
    permissions: '/permissions',
    myPermissions: '/permissions/mine',

    // Workspaces (the "Workspaces" feature's flat list — see @/features/workspaces).
    // Self-service creation (Phase 20) POSTs to the same path — any authenticated user.
    workspaces: '/workspaces',
    // Invite management (Phase 12) — pending invites of one workspace: list, resend, revoke.
    workspaceInvites: (workspaceId: string) =>
        `/workspaces/${workspaceId}/invites`,
    workspaceInviteById: (workspaceId: string, inviteId: string) =>
        `/workspaces/${workspaceId}/invites/${inviteId}`,
    workspaceInviteResend: (workspaceId: string, inviteId: string) =>
        `/workspaces/${workspaceId}/invites/${inviteId}/resend`,
    // Outbound webhooks (Phase 14) — endpoints of one workspace, test event, delivery log.
    webhooks: (workspaceId: string) => `/workspaces/${workspaceId}/webhooks`,
    webhookEventTypes: (workspaceId: string) =>
        `/workspaces/${workspaceId}/webhooks/event-types`,
    webhookById: (workspaceId: string, webhookId: string) =>
        `/workspaces/${workspaceId}/webhooks/${webhookId}`,
    webhookRotateSecret: (workspaceId: string, webhookId: string) =>
        `/workspaces/${workspaceId}/webhooks/${webhookId}/rotate-secret`,
    webhookTest: (workspaceId: string, webhookId: string) =>
        `/workspaces/${workspaceId}/webhooks/${webhookId}/test`,
    webhookDeliveries: (workspaceId: string, webhookId: string) =>
        `/workspaces/${workspaceId}/webhooks/${webhookId}/deliveries`,
    webhookDeliveryById: (
        workspaceId: string,
        webhookId: string,
        deliveryId: string,
    ) =>
        `/workspaces/${workspaceId}/webhooks/${webhookId}/deliveries/${deliveryId}`,
    // Per-workspace API keys (Phase 13) — always the SESSION workspace ("mine"): list/create, scopes, revoke.
    workspaceApiKeys: '/workspaces/mine/api-keys',
    workspaceApiKeyScopes: '/workspaces/mine/api-keys/scopes',
    workspaceApiKeyById: (apiKeyId: string) =>
        `/workspaces/mine/api-keys/${apiKeyId}`,
    // Branding and settings of the session workspace (Phase 11, workspace admin)
    workspaceMySettings: '/workspaces/mine/settings',
    workspaceMyLogo: '/workspaces/mine/logo',
    // Platform admin: suspend / reactivate a workspace directly (Phase 17)
    workspaceSuspend: (workspaceId: string) =>
        `/workspaces/${workspaceId}/suspend`,
    workspaceReactivate: (workspaceId: string) =>
        `/workspaces/${workspaceId}/reactivate`,

    // Public workspace-invite accept flow — no auth
    workspaceInvite: (token: string) => `/invites/${token}`,

    // SuperAdmin-only — another user's workspaces/roles
    userWorkspaces: (userId: string) => `/users/${userId}/workspaces`,

    // Settings
    settingsTheme: '/settings/theme',

    // Activity Log
    activity: '/activity',
    userActivity: (userId: string) => `/activity/users/${userId}`,
    entityActivity: (type: string, id: string) =>
        `/activity/entities/${type}/${id}`,

    // Account credentials — one-shot initial rotation for sessions flagged
    // must_change_credentials (seeded admin). Single atomic replacement for
    // the old PUT /users/me/email + POST /users/me/change-password pair.
    accountCredentialsInitial: '/account/credentials/initial',

    // Account Settings
    accountProfile: '/account/profile',
    accountSecurity: '/account/security',
    accountNotifications: '/account/notifications',
    accountBilling: '/account/billing',
    // Not actually account-scoped on the backend — IntegrationsController.cs
    // is a top-level "api/v1/integrations" route (app-wide, SuperAdmin-write),
    // not "api/v1/account/integrations". Kept the name for now since callers
    // already use it as if it were part of the account settings group.
    accountIntegrations: '/integrations',

    // Account phone numbers — a separate resource, not nested in accountProfile
    accountPhoneNumbers: '/account/phone-numbers',
    accountPhoneNumberById: (id: string) => `/account/phone-numbers/${id}`,
    // Phase 6: confirm a number with an SMS code (403 Feature.Disabled while the SMS service is inactive)
    accountPhoneNumberSendCode: (id: string) =>
        `/account/phone-numbers/${id}/send-code`,
    accountPhoneNumberConfirm: (id: string) =>
        `/account/phone-numbers/${id}/confirm`,

    // Account addresses — a separate resource, not nested in accountProfile
    accountAddresses: '/account/addresses',
    accountAddressById: (id: string) => `/account/addresses/${id}`,

    // Account Activity Log
    accountLogs: '/account/logs',

    // Account MFA management
    accountMfaStatus: '/account/mfa',
    accountMfaEnable: '/account/mfa/enable',
    accountMfaConfirm: '/account/mfa/confirm',
    accountMfaDisable: '/account/mfa/disable',
    accountMfaRecoveryCodesRegenerate: '/account/mfa/recovery-codes/regenerate',

    // Account connected sign-in methods (Phase 9)
    accountExternalLogins: '/account/external-logins',
    accountExternalLoginsGoogle: '/account/external-logins/google',
    accountExternalLoginByProvider: (provider: string) =>
        `/account/external-logins/${provider}`,

    // Account push devices (Phase 7)
    accountPushDevices: '/account/push-devices',
    accountPushDeviceById: (id: string) => `/account/push-devices/${id}`,
    accountPushDevicesTest: '/account/push-devices/test',

    // Account sessions
    accountSessions: '/account/sessions',
    accountSessionsOthers: '/account/sessions/others',
    accountSessionById: (id: string) => `/account/sessions/${id}`,

    // Notifications (user inbox)
    notifications: '/notifications',
    notificationsUnreadCount: '/notifications/unread-count',
    notificationsReadAll: '/notifications/read-all',
    notificationRead: (id: string) => `/notifications/${id}/read`,
    notificationArchive: (id: string) => `/notifications/${id}/archive`,
    notificationById: (id: string) => `/notifications/${id}`,

    // Notifications (admin)
    notificationsSend: '/notifications/send',
    notificationsSent: '/notifications/sent',
    notificationsSentById: (id: string) => `/notifications/sent/${id}`,

    // Jobs (JobsController, base "api/v1/jobs"; platform-admin only, handler-gated)
    jobs: '/jobs',
    jobByKey: (key: string) => `/jobs/${encodeURIComponent(key)}`,
    jobSchedule: (key: string) => `/jobs/${encodeURIComponent(key)}/schedule`,
    jobCronDescribe: '/jobs/cron/describe',
    jobRuns: (key: string) => `/jobs/${encodeURIComponent(key)}/runs`,
    jobTrigger: (key: string) => `/jobs/${encodeURIComponent(key)}/trigger`,
    jobRunById: (runId: string) => `/jobs/runs/${encodeURIComponent(runId)}`,
    jobRunLogs: (runId: string) =>
        `/jobs/runs/${encodeURIComponent(runId)}/logs`,
    jobRunLogsExport: (runId: string) =>
        `/jobs/runs/${encodeURIComponent(runId)}/logs/export`,
    jobsHub: '/hubs/jobs',

    // SignalR hub
    notificationsHub: '/hubs/notifications',
}

export default endpointConfig
