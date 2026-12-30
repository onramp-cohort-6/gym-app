import { lazy } from 'react'
import { lazyFeature } from '@/components/FeatureGuard/lazyFeature'
import { FEATURE_KEYS } from '@/configs/featureKeys'
import { PERMISSION } from '@/domain/constants/permissions.constant'
import authRoute from './authRoute'
import othersRoute from './othersRoute'
import downloadRoute from './downloadRoute'
import type { Routes } from '@/kit/types/routes'

export const publicRoutes: Routes = [...authRoute, ...downloadRoute]

export const protectedRoutes: Routes = [
    {
        key: 'users',
        path: '/users',
        component: lazyFeature(
            FEATURE_KEYS.users,
            () => import('@/features/users'),
        ),
        authority: [PERMISSION.usersRead],
    },
    {
        key: 'userDetails',
        path: '/users/:id',
        component: lazyFeature(
            FEATURE_KEYS.users,
            () => import('@/features/users/details'),
        ),
        authority: [PERMISSION.usersRead],
        meta: { pageBackgroundType: 'plain', pageContainerType: 'contained' },
    },
    {
        key: 'userCreate',
        path: '/users/new',
        component: lazyFeature(
            FEATURE_KEYS.users,
            () => import('@/features/users/create'),
        ),
        authority: ['super_admin'],
        meta: { pageContainerType: 'gutterless' },
    },
    {
        key: 'userEdit',
        path: '/users/:id/edit',
        component: lazyFeature(
            FEATURE_KEYS.users,
            () => import('@/features/users/edit'),
        ),
        authority: ['super_admin'],
        meta: { pageContainerType: 'gutterless' },
    },
    {
        key: 'setup',
        path: '/setup',
        component: lazy(() => import('@/features/setup')),
        authority: ['super_admin'],
    },
    {
        key: 'platform',
        path: '/platform',
        component: lazyFeature(
            FEATURE_KEYS.platformPage,
            () => import('@/features/platform'),
        ),
        authority: ['super_admin'],
    },
    {
        key: 'jobs',
        path: '/jobs',
        component: lazy(() => import('@/features/jobs')),
        authority: ['super_admin'],
    },
    {
        key: 'jobDetail',
        path: '/jobs/:key',
        component: lazy(() => import('@/features/jobs/JobDetail')),
        authority: ['super_admin'],
    },
    {
        key: 'jobRunDetail',
        path: '/jobs/:key/runs/:runId',
        component: lazy(() => import('@/features/jobs/JobRunDetail')),
        authority: ['super_admin'],
    },
    {
        key: 'permissions',
        path: '/permissions',
        component: lazyFeature(
            FEATURE_KEYS.permissions,
            () => import('@/features/permissions'),
        ),
        authority: ['super_admin'],
    },
    {
        key: 'roles',
        path: '/roles',
        component: lazyFeature(
            FEATURE_KEYS.roles,
            () => import('@/features/roles'),
        ),
        authority: ['super_admin'],
    },
    {
        key: 'listPageDemo',
        path: '/list-page-demo',
        component: lazyFeature(
            FEATURE_KEYS.roles,
            () => import('@/features/list-page-demo'),
        ),
        authority: ['super_admin'],
    },
    {
        key: 'gymMembers',
        path: '/gym/members',
        component: lazy(() => import('@/features/gym/members')),
        // Front desk opens it for the join requests only.
        authority: [PERMISSION.usersRead, PERMISSION.checkInManage],
    },
    {
        key: 'gymMemberDetails',
        path: '/gym/members/:userId',
        component: lazy(() => import('@/features/gym/members/details')),
        authority: [PERMISSION.usersRead],
    },
    {
        key: 'gymKnowledge',
        path: '/gym/knowledge',
        component: lazyFeature(
            FEATURE_KEYS.gymAiAssistant,
            () => import('@/features/gym/knowledge'),
        ),
        authority: [PERMISSION.knowledgeManage],
    },
    {
        key: 'gymEscalations',
        path: '/gym/escalations',
        component: lazyFeature(
            FEATURE_KEYS.gymAiAssistant,
            () => import('@/features/gym/escalations'),
        ),
        authority: [PERMISSION.knowledgeManage],
    },
    {
        key: 'feedModeration',
        path: '/gym/feed-moderation',
        component: lazyFeature(
            FEATURE_KEYS.gymSocial,
            () => import('@/features/gym/feed-moderation'),
        ),
        authority: [PERMISSION.moderationManage],
    },
    {
        key: 'checkInSetup',
        path: '/gym/check-in-qr',
        component: lazy(() => import('@/features/gym/check-in-setup')),
        authority: [PERMISSION.checkInManage],
    },
    {
        key: 'generalChat',
        path: '/gym/general-chat',
        component: lazyFeature(
            FEATURE_KEYS.gymChat,
            () => import('@/features/gym/general-chat'),
        ),
        authority: [PERMISSION.moderationManage],
    },
    {
        key: 'bookingRequests',
        path: '/gym/bookings',
        component: lazyFeature(
            FEATURE_KEYS.gymServices,
            () => import('@/features/gym/booking-requests'),
        ),
        authority: [PERMISSION.bookingsManage],
    },
    {
        key: 'reportCases',
        path: '/report-cases',
        component: lazyFeature(
            FEATURE_KEYS.gymReports,
            () => import('@/features/report-cases'),
        ),
        authority: [PERMISSION.moderationManage],
    },
    {
        key: 'comeback',
        path: '/comeback',
        component: lazyFeature(
            FEATURE_KEYS.gymComeback,
            () => import('@/features/comeback'),
        ),
        authority: [PERMISSION.notificationsManage],
    },
    {
        key: 'comebackResults',
        path: '/comeback/results',
        component: lazyFeature(
            FEATURE_KEYS.gymComeback,
            () => import('@/features/comeback/results'),
        ),
        authority: [PERMISSION.notificationsManage],
    },
    {
        key: 'shopProducts',
        path: '/gym/shop/products',
        component: lazyFeature(
            FEATURE_KEYS.gymShop,
            () => import('@/features/gym/shop-products'),
        ),
        authority: [PERMISSION.shopManage],
    },
    {
        key: 'aiUsage',
        path: '/gym/ai-usage',
        component: lazy(() => import('@/features/gym/ai-usage')),
        authority: [PERMISSION.dashboardAccess],
    },
    {
        key: 'checkInLog',
        path: '/gym/check-ins',
        component: lazyFeature(
            FEATURE_KEYS.gymCheckIn,
            () => import('@/features/gym/check-in-log'),
        ),
        authority: [PERMISSION.checkInManage],
    },
    {
        key: 'membershipPlans',
        path: '/gym/membership-plans',
        component: lazyFeature(
            FEATURE_KEYS.gymMemberships,
            () => import('@/features/gym/membership-plans'),
        ),
        authority: [PERMISSION.membershipsManage],
    },
    {
        key: 'subscriptions',
        path: '/gym/subscriptions',
        component: lazyFeature(
            FEATURE_KEYS.gymMemberships,
            () => import('@/features/gym/subscriptions'),
        ),
        authority: [PERMISSION.membershipsManage],
    },
    {
        key: 'shopCategories',
        path: '/gym/shop/categories',
        component: lazyFeature(
            FEATURE_KEYS.gymShop,
            () => import('@/features/gym/shop-categories'),
        ),
        authority: [PERMISSION.shopManage],
    },
    {
        key: 'shopReservations',
        path: '/gym/shop/reservations',
        component: lazyFeature(
            FEATURE_KEYS.gymShop,
            () => import('@/features/gym/shop-reservations'),
        ),
        authority: [PERMISSION.shopFulfil],
    },
    {
        key: 'pointRules',
        path: '/gym/points/rules',
        component: lazyFeature(
            FEATURE_KEYS.gymCheckIn,
            () => import('@/features/gym/point-rules'),
        ),
        authority: [PERMISSION.pointsRulesManage],
    },
    {
        key: 'adjustPoints',
        path: '/gym/points/adjust',
        component: lazyFeature(
            FEATURE_KEYS.gymCheckIn,
            () => import('@/features/gym/adjust-points'),
        ),
        authority: [PERMISSION.pointsAdjust],
    },
    {
        key: 'challenges',
        path: '/gym/challenges',
        component: lazyFeature(
            FEATURE_KEYS.gymChallenges,
            () => import('@/features/gym/challenges'),
        ),
        authority: [PERMISSION.challengesManage],
    },
    {
        key: 'gymListing',
        path: '/gym/directory',
        component: lazy(() => import('@/features/gym/directory-listing')),
        authority: [PERMISSION.usersManage],
    },
    {
        key: 'gymSettings',
        path: '/gym/settings',
        component: lazy(() => import('@/features/gym/settings')),
        authority: [PERMISSION.usersManage],
    },
    {
        key: 'workspaces',
        path: '/workspaces',
        component: lazy(() => import('@/features/workspaces')),
        authority: ['super_admin'],
    },
    {
        key: 'workspaceCreate',
        path: '/workspaces/new',
        component: lazyFeature(
            FEATURE_KEYS.workspaceCreation,
            () => import('@/features/workspaces/create'),
        ),
        // Platform admin only (M1.20-D); the feature switch still applies on top.
        authority: ['super_admin'],
    },
    // Gym
    {
        key: 'availability',
        path: '/availability',
        component: lazyFeature(
            FEATURE_KEYS.gymServices,
            () => import('@/features/availability'),
        ),
        authority: ['availability.manage', 'super_admin'],
    },
    {
        key: 'services',
        path: '/services',
        component: lazyFeature(
            FEATURE_KEYS.gymServices,
            () => import('@/features/services'),
        ),
        authority: ['services.manage'],
    },
    {
        key: 'sessions',
        path: '/sessions',
        component: lazyFeature(
            FEATURE_KEYS.gymServices,
            () => import('@/features/sessions'),
        ),
        authority: ['services.manage'],
    },
    {
        key: 'spaces',
        path: '/spaces',
        component: lazyFeature(
            FEATURE_KEYS.gymServices,
            () => import('@/features/spaces'),
        ),
        authority: ['services.manage'],
    },
    // Account
    {
        key: 'accountSettings',
        path: '/account/settings',
        component: lazy(() => import('@/features/account/settings')),
        authority: [],
        meta: { pageContainerType: 'gutterless' },
    },
    {
        key: 'accountActivityLog',
        path: '/account/activity-log',
        component: lazy(() => import('@/features/account/activity-log')),
        authority: [],
    },
    {
        key: 'accountRolesPermissions',
        path: '/account/roles-permissions',
        component: lazy(() => import('@/features/account/roles-permissions')),
        authority: [PERMISSION.rolesManage],
    },
    {
        key: 'notifications',
        path: '/notifications',
        component: lazyFeature(
            FEATURE_KEYS.notificationsInbox,
            () => import('@/features/notifications'),
        ),
        authority: [],
    },
    {
        key: 'notificationsCompose',
        path: '/notifications/compose',
        component: lazyFeature(
            FEATURE_KEYS.notificationsCompose,
            () => import('@/features/notifications/compose'),
        ),
        authority: ['notifications.manage', 'super_admin'],
    },
    {
        key: 'notificationsSent',
        path: '/notifications/sent',
        component: lazyFeature(
            FEATURE_KEYS.notificationsSent,
            () => import('@/features/notifications/sent'),
        ),
        authority: ['notifications.manage', 'super_admin'],
    },
    {
        key: 'activityLog',
        path: '/activity-log',
        component: lazyFeature(
            FEATURE_KEYS.activityLog,
            () => import('@/features/activity-log'),
        ),
        authority: ['super_admin', 'admin'],
    },
    // Dashboard
    {
        key: 'dashboard',
        path: '/dashboard',
        component: lazyFeature(
            FEATURE_KEYS.dashboard,
            () => import('@/features/dashboard/home'),
        ),
        authority: [],
    },
    // Changelog
    {
        key: 'changelog',
        path: '/changelog',
        component: lazyFeature(
            FEATURE_KEYS.changelog,
            () => import('@/features/changelog'),
        ),
        authority: [],
        meta: { pageBackgroundType: 'plain', pageContainerType: 'contained' },
    },
    ...othersRoute,
]
