import {
    PiUsersDuotone,
    PiUsersThreeDuotone,
    PiKeyDuotone,
    PiBuildingsDuotone,
    PiChartBarDuotone,
    PiShieldStarDuotone,
    PiGearDuotone,
    PiClockDuotone,
    PiBarbellDuotone,
    PiFlagDuotone,
    PiCalendarDuotone,
    PiMapPinDuotone,
    PiQrCodeDuotone,
    PiShieldCheckDuotone,
    PiCalendarCheckDuotone,
    PiPackageDuotone,
    PiSparkleDuotone,
    PiClipboardTextDuotone,
    PiTagDuotone,
    PiTicketDuotone,
    PiCardsDuotone,
    PiRepeatDuotone,
    PiStarDuotone,
    PiPlusMinusDuotone,
    PiTrophyDuotone,
    PiSlidersHorizontalDuotone,
    PiStorefrontDuotone,
    PiIdentificationCardDuotone,
    PiBooksDuotone,
    PiChatsCircleDuotone,
    PiArrowUUpLeftDuotone,
    PiImagesSquareDuotone,
} from 'react-icons/pi'
import { TbActivity, TbShield, TbBell } from 'react-icons/tb'
import type { JSX } from 'react'

export type NavigationIcons = Record<string, JSX.Element>

/**
 * Icon key → element map for nav entries in `@/configs/navigation.config`.
 *
 * App-owned like the tree itself: a product registers its own icon keys here
 * instead of editing `src/kit/configs/navigation-icon.config.tsx`, which
 * re-exports this map for the kit menu/search templates. Keys with no entry
 * render no icon (the templates tolerate a missing key).
 */
const navigationIcon: NavigationIcons = {
    userManagement: <PiUsersThreeDuotone />,
    users: <PiUsersDuotone />,
    permissions: <PiKeyDuotone />,
    roles: <TbShield />,
    workspaces: <PiBuildingsDuotone />,
    dashboard: <PiChartBarDuotone />,
    notifications: <TbBell />,
    activityLog: <TbActivity />,
    accountRolesPermissions: <PiShieldStarDuotone />,
    jobs: <PiGearDuotone />,
    availability: <PiClockDuotone />,
    services: <PiBarbellDuotone />,
    sessions: <PiCalendarDuotone />,
    spaces: <PiMapPinDuotone />,
    gym: <PiBarbellDuotone />,
    checkInSetup: <PiQrCodeDuotone />,
    moderation: <PiShieldCheckDuotone />,
    generalChat: <PiChatsCircleDuotone />,
    bookingRequests: <PiCalendarCheckDuotone />,
    reportCases: <PiFlagDuotone />,
    shopProducts: <PiPackageDuotone />,
    aiUsage: <PiSparkleDuotone />,
    checkInLog: <PiClipboardTextDuotone />,
    shopCategories: <PiTagDuotone />,
    shopReservations: <PiTicketDuotone />,
    pointRules: <PiStarDuotone />,
    adjustPoints: <PiPlusMinusDuotone />,
    challenges: <PiTrophyDuotone />,
    gymSettings: <PiSlidersHorizontalDuotone />,
    gymListing: <PiStorefrontDuotone />,
    gymMembers: <PiIdentificationCardDuotone />,
    membershipPlans: <PiCardsDuotone />,
    subscriptions: <PiRepeatDuotone />,
    gymKnowledge: <PiBooksDuotone />,
    gymEscalations: <PiChatsCircleDuotone />,
    comeback: <PiArrowUUpLeftDuotone />,
    comebackResults: <PiChartBarDuotone />,
    feedModeration: <PiImagesSquareDuotone />,
}

export default navigationIcon
