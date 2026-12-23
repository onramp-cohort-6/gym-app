import {
    NAV_ITEM_TYPE_ITEM,
    NAV_ITEM_TYPE_COLLAPSE,
} from '@/domain/constants/navigation.constant'
import { PERMISSION } from '@/domain/constants/permissions.constant'
import type { NavigationTree } from '@/kit/types/navigation'

/**
 * The application's navigation tree — app-owned, like routes.config.
 *
 * Products built on this starter add/remove/reorder their own nav entries
 * HERE, not inside `src/kit/`. The kit file
 * `src/kit/configs/navigation.config/index.ts` is a compatibility shim that
 * re-exports this default export for the kit nav templates — do not move
 * entries back into it.
 *
 * Icon keys (`icon`) resolve through `@/configs/navigation-icon.config`;
 * `translateKey` falls back to `title` when no locale entry exists.
 * `authority` gates visibility the same way route `authority` gates access.
 */
const navigationConfig: NavigationTree[] = [
    {
        key: 'dashboard',
        path: '/dashboard',
        title: 'Dashboard',
        translateKey: 'nav.dashboard',
        icon: 'dashboard',
        type: NAV_ITEM_TYPE_ITEM,
        authority: [],
        subMenu: [],
    },
    {
        key: 'gym',
        path: '',
        title: 'Gym',
        translateKey: 'nav.gym',
        icon: 'gym',
        type: NAV_ITEM_TYPE_COLLAPSE,
        authority: [
            PERMISSION.checkInManage,
            PERMISSION.shopManage,
            PERMISSION.shopFulfil,
            PERMISSION.pointsRulesManage,
        ],
        subMenu: [
            {
                key: 'gym.checkInSetup',
                path: '/gym/check-in-qr',
                title: 'Check-in QR',
                translateKey: 'nav.checkInSetup',
                icon: 'checkInSetup',
                type: NAV_ITEM_TYPE_ITEM,
                authority: [PERMISSION.checkInManage],
                subMenu: [],
            },
            {
                key: 'gym.shopReservations',
                path: '/gym/shop/reservations',
                title: 'Reservations',
                translateKey: 'nav.shopReservations',
                icon: 'shopReservations',
                type: NAV_ITEM_TYPE_ITEM,
                authority: [PERMISSION.shopFulfil],
                subMenu: [],
            },
            {
                key: 'gym.shopProducts',
                path: '/gym/shop/products',
                title: 'Products',
                translateKey: 'nav.shopProducts',
                icon: 'shopProducts',
                type: NAV_ITEM_TYPE_ITEM,
                authority: [PERMISSION.shopManage],
                subMenu: [],
            },
            {
                key: 'gym.aiUsage',
                path: '/gym/ai-usage',
                title: 'AI usage',
                translateKey: 'nav.aiUsage',
                icon: 'aiUsage',
                type: NAV_ITEM_TYPE_ITEM,
                authority: [PERMISSION.dashboardAccess],
                subMenu: [],
            },
            {
                key: 'gym.checkInLog',
                path: '/gym/check-ins',
                title: 'Check-in log',
                translateKey: 'nav.checkInLog',
                icon: 'checkInLog',
                type: NAV_ITEM_TYPE_ITEM,
                authority: [PERMISSION.checkInManage],
                subMenu: [],
            },
            {
                key: 'gym.shopCategories',
                path: '/gym/shop/categories',
                title: 'Categories',
                translateKey: 'nav.shopCategories',
                icon: 'shopCategories',
                type: NAV_ITEM_TYPE_ITEM,
                authority: [PERMISSION.shopManage],
                subMenu: [],
            },
            {
                key: 'gym.pointRules',
                path: '/gym/points/rules',
                title: 'Point rules',
                translateKey: 'nav.pointRules',
                icon: 'pointRules',
                type: NAV_ITEM_TYPE_ITEM,
                authority: [PERMISSION.pointsRulesManage],
                subMenu: [],
            },
        ],
    },
    {
        key: 'userManagement',
        path: '',
        title: 'User Management',
        translateKey: 'nav.userManagement',
        icon: 'userManagement',
        type: NAV_ITEM_TYPE_COLLAPSE,
        authority: [],
        subMenu: [
            {
                key: 'userManagement.users',
                path: '/users',
                title: 'Users',
                translateKey: 'nav.users',
                icon: 'users',
                type: NAV_ITEM_TYPE_ITEM,
                authority: [],
                subMenu: [],
            },
            {
                key: 'userManagement.platform',
                path: '/platform',
                title: 'Platform',
                translateKey: 'nav.platform',
                icon: 'permissions',
                type: NAV_ITEM_TYPE_ITEM,
                authority: ['super_admin'],
                subMenu: [],
            },
            {
                key: 'userManagement.jobs',
                path: '/jobs',
                title: 'Jobs',
                translateKey: 'nav.jobs',
                icon: 'jobs',
                type: NAV_ITEM_TYPE_ITEM,
                authority: ['super_admin'],
                subMenu: [],
            },
            {
                key: 'userManagement.permissions',
                path: '/permissions',
                title: 'Permissions',
                translateKey: 'nav.permissions',
                icon: 'permissions',
                type: NAV_ITEM_TYPE_ITEM,
                authority: ['super_admin'],
                subMenu: [],
            },
            {
                key: 'userManagement.roles',
                path: '/roles',
                title: 'Roles',
                translateKey: 'nav.roles',
                icon: 'roles',
                type: NAV_ITEM_TYPE_ITEM,
                authority: ['super_admin'],
                subMenu: [],
            },
            {
                key: 'userManagement.rolesPermissions',
                path: '/account/roles-permissions',
                title: 'Roles & Permissions',
                translateKey: 'nav.accountRolesPermissions',
                icon: 'accountRolesPermissions',
                type: NAV_ITEM_TYPE_ITEM,
                authority: [],
                subMenu: [],
            },
        ],
    },
    {
        key: 'services',
        path: '/services',
        title: 'Services',
        translateKey: 'nav.services',
        icon: 'services',
        type: NAV_ITEM_TYPE_ITEM,
        authority: ['services.manage'],
        subMenu: [],
    },
    {
        key: 'notifications',
        path: '/notifications',
        title: 'Notifications',
        translateKey: 'nav.notifications',
        icon: 'notifications',
        type: NAV_ITEM_TYPE_ITEM,
        authority: [],
        subMenu: [],
    },
    {
        key: 'activityLog',
        path: '/activity-log',
        title: 'Activity Log',
        translateKey: 'nav.activityLog',
        icon: 'activityLog',
        type: NAV_ITEM_TYPE_ITEM,
        authority: ['super_admin', 'admin'],
        subMenu: [],
    },
]

export default navigationConfig
