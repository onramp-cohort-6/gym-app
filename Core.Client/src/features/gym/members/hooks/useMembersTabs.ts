import { useMemo, useState } from 'react'
import {
    PERMISSION,
    PLATFORM_ADMIN_AUTHORITY,
} from '@/domain/constants/permissions.constant'
import { useSessionUser } from '@/store/authStore'
import type { MembersTab, MembersTabsState } from '../interfaces'

const TAB_PERMISSION: Record<MembersTab, string> = {
    members: PERMISSION.usersRead,
    pending: PERMISSION.checkInManage,
}
const TABS: MembersTab[] = ['members', 'pending']

/** The tabs the signed-in user may open. Front desk decides on join requests but cannot read the members list. */
export default function useMembersTabs(): MembersTabsState {
    const authority = useSessionUser((state) => state.user.authority)
    const [selected, setSelected] = useState<MembersTab>('members')

    const tabs = useMemo(
        () =>
            TABS.filter(
                (tab) =>
                    authority?.includes(PLATFORM_ADMIN_AUTHORITY) ||
                    authority?.includes(TAB_PERMISSION[tab]),
            ),
        [authority],
    )

    return {
        tabs,
        active: tabs.includes(selected) ? selected : tabs[0],
        select: setSelected,
    }
}
