import { useMemo } from 'react'
import navigationConfig from '@/configs/navigation.config'
import { NAVIGATION_FEATURES } from '@/configs/featureKeys'
import { useIsGymAdmin } from '@/hooks/useIsGymAdmin'
import { useMePolicy } from '@/hooks/useMePolicy'
import type { NavigationTree } from '@/kit/types/navigation'

/** Entries whose page the server opens to gym admins only; no permission says so. */
const GYM_ADMIN_ENTRIES = ['gym.settings', 'gym.listing', 'gym.aiUsage']

/**
 * The navigation tree without the entries whose feature is off for the signed-in user in the session
 * organisation. Entries with no feature always show; while the policy loads, entries that need a feature
 * stay hidden (fail closed), and so do gym-admin entries until the role is known. A collapse group with nothing left inside is dropped.
 */
const useNavigationTree = (): NavigationTree[] => {
    const { isReady, features } = useMePolicy()
    const isGymAdmin = useIsGymAdmin()

    return useMemo(() => {
        const visible = (item: NavigationTree): boolean => {
            if (GYM_ADMIN_ENTRIES.includes(item.key) && !isGymAdmin)
                return false
            const feature = NAVIGATION_FEATURES[item.key]
            return !feature || (isReady && features.includes(feature))
        }
        const filter = (items: NavigationTree[]): NavigationTree[] =>
            items
                .filter(visible)
                .map((item) => ({ ...item, subMenu: filter(item.subMenu) }))
                .filter(
                    (item) =>
                        item.type !== 'collapse' || item.subMenu.length > 0,
                )
        return filter(navigationConfig)
    }, [isReady, features, isGymAdmin])
}

export default useNavigationTree
