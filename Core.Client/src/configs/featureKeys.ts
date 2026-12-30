/**
 * Feature-registry keys the backend reports in `GET /me/policy` (`features`). A key is listed only
 * when it is on at platform, organisation and membership level for the signed-in user in the
 * session organisation. This is a separate concept from `features.config.ts` ("coming soon" flags).
 * Mirrors `FeatureRegistry.Keys` in the backend; inventory keys are added by the inventory project.
 */
export const FEATURE_KEYS = {
    signUp: 'signUp',
    inviteByEmail: 'inviteByEmail',
    users: 'users',
    usersForceAdd: 'usersForceAdd',
    roles: 'roles',
    permissions: 'permissions',
    platformPage: 'platformPage',
    activityLog: 'activityLog',
    notificationsInbox: 'notifications.inbox',
    notificationsCompose: 'notifications.compose',
    notificationsSent: 'notifications.sent',
    workspaceCreation: 'workspaceCreation',
    workspaceSwitcher: 'workspaceSwitcher',
    dashboard: 'dashboard',
    changelog: 'changelog',
    apiKeys: 'apiKeys',
    socialLogin: 'socialLogin',
    gymCheckIn: 'gym.checkIn',
    gymChallenges: 'gym.challenges',
    gymShop: 'gym.shop',
    gymServices: 'gym.services',
    gymSocial: 'gym.social',
    gymChat: 'gym.chat',
    gymTrainTogether: 'gym.trainTogether',
    gymReports: 'gym.reports',
    gymComeback: 'gym.comeback',
    gymAiAssistant: 'gym.ai.assistant',
    gymAiBuddyMatching: 'gym.ai.buddyMatching',
    gymAiCoach: 'gym.ai.coach',
    gymMemberships: 'gym.memberships',
    gymAccounting: 'gym.accounting',
} as const

export type FeatureKey = (typeof FEATURE_KEYS)[keyof typeof FEATURE_KEYS]

/** Navigation entry key to the feature that must be on for the entry to show. Entries not listed always show. */
export const NAVIGATION_FEATURES: Record<string, FeatureKey> = {
    dashboard: FEATURE_KEYS.dashboard,
    'moderation.generalChat': FEATURE_KEYS.gymChat,
    'moderation.feed': FEATURE_KEYS.gymSocial,
    'gym.pointRules': FEATURE_KEYS.gymCheckIn,
    'gym.adjustPoints': FEATURE_KEYS.gymCheckIn,
    'gym.challenges': FEATURE_KEYS.gymChallenges,
    'gym.shopReservations': FEATURE_KEYS.gymShop,
    'gym.shopProducts': FEATURE_KEYS.gymShop,
    'gym.checkInLog': FEATURE_KEYS.gymCheckIn,
    'gym.shopCategories': FEATURE_KEYS.gymShop,
    'gym.plans': FEATURE_KEYS.gymMemberships,
    'gym.subscriptions': FEATURE_KEYS.gymMemberships,
    'gym.knowledge': FEATURE_KEYS.gymAiAssistant,
    'gym.escalations': FEATURE_KEYS.gymAiAssistant,
    'userManagement.users': FEATURE_KEYS.users,
    'userManagement.platform': FEATURE_KEYS.platformPage,
    'userManagement.permissions': FEATURE_KEYS.permissions,
    'userManagement.roles': FEATURE_KEYS.roles,
    notifications: FEATURE_KEYS.notificationsInbox,
    activityLog: FEATURE_KEYS.activityLog,
    'gym.bookingRequests': FEATURE_KEYS.gymServices,
    reportCases: FEATURE_KEYS.gymReports,
    comeback: FEATURE_KEYS.gymComeback,
    comebackResults: FEATURE_KEYS.gymComeback,
    availability: FEATURE_KEYS.gymServices,
    services: FEATURE_KEYS.gymServices,
    sessions: FEATURE_KEYS.gymServices,
    spaces: FEATURE_KEYS.gymServices,
}
