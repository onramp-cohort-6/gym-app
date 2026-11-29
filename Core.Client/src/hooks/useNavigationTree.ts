import { useMemo } from 'react'
import navigationConfig from '@/configs/navigation.config'
import { NAVIGATION_FEATURES } from '@/configs/featureKeys'
import { useMePolicy } from '@/hooks/useMePolicy'
import type { NavigationTree } from '@/kit/types/navigation'

/**
 * The navigation tree without the entries whose feature is off for the signed-in user in the session
 * organisation. Entries with no feature always show; while the policy loads, entries that need a feature
 * stay hidden (fail closed). A collapse group with nothing left inside is dropped.
 */
const useNavigationTree = (): NavigationTree[] => {
    const { isReady, features } = useMePolicy()

    return useMemo(() => {
        const visible = (item: NavigationTree): boolean => {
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
    }, [isReady, features])
}

export default useNavigationTree
