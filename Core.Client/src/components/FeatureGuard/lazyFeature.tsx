import { lazy } from 'react'
import FeatureGuard from '.'
import type { ComponentType, LazyExoticComponent } from 'react'
import type { FeatureKey } from '@/configs/featureKeys'

/**
 * Lazy route component that only renders when `featureKey` is enabled (otherwise access-denied).
 * Drop-in for `lazy(() => import(...))` in the route config, so the route type is unchanged.
 */
export function lazyFeature<C extends ComponentType>(
    featureKey: FeatureKey,
    importer: () => Promise<{ default: C }>,
): LazyExoticComponent<C> {
    return lazy(async () => {
        const module = await importer()
        const Page = module.default as ComponentType<Record<string, unknown>>
        const Guarded = (props: Record<string, unknown>) => (
            <FeatureGuard featureKey={featureKey}>
                <Page {...props} />
            </FeatureGuard>
        )
        return { default: Guarded as unknown as C }
    })
}
