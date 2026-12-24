/**
 * Permission names the client reads from the access token (`permission` claims, mirrored into `user.authority`).
 * They must match `PermissionCatalog` in the backend. Never write these strings anywhere else.
 */
export const PERMISSION = {
    /** Open the staff web dashboard. Members use the mobile app. */
    dashboardAccess: 'dashboard.access',
    /** Manage the gym's services, spaces and any coach's hours. */
    servicesManage: 'services.manage',
    checkInManage: 'checkin.manage',
    bookingsManage: 'bookings.manage',
    /** See report cases and act on them (hide, remove, warn, dismiss). */
    moderationManage: 'moderation.manage',
    /** Manage the gym's membership plans and the members' subscriptions. */
    membershipsManage: 'memberships.manage',
    shopManage: 'shop.manage',
    shopFulfil: 'shop.fulfil',
    pointsRulesManage: 'points.rules.manage',
    pointsAdjust: 'points.adjust',
    challengesManage: 'challenges.manage',
    usersManage: 'users.manage',
    usersRead: 'users.read',
    rolesManage: 'roles.manage',
    knowledgeManage: 'knowledge.manage',
    /** Send notifications and run the Comeback campaigns. */
    notificationsManage: 'notifications.manage',
} as const

/** The flag `user.authority` carries for a platform admin (who holds every permission). */
export const PLATFORM_ADMIN_AUTHORITY = 'super_admin'
