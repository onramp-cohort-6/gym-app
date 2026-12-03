import Tag from '@/kit/ui/Tag'
import Tooltip from '@/kit/ui/Tooltip'
import { featureFlag } from '@/configs/features.config'
import type { ComingSoonBadgeProps, ComingSoonNoticeProps } from './interfaces'

/**
 * Small badge marking a feature that isn't usable yet. Hovering shows the
 * flag's user-facing `message`. Pair with `isFeatureAvailable(key)` to disable
 * the control it sits on.
 */
export const ComingSoonBadge = ({
    feature,
    label = 'Coming soon',
    className,
    tooltip = true,
}: ComingSoonBadgeProps) => {
    const tag = (
        <Tag className={`text-xs whitespace-nowrap ${className ?? ''}`}>
            {label}
        </Tag>
    )
    if (!tooltip) return tag
    return <Tooltip title={featureFlag(feature).message}>{tag}</Tooltip>
}

/**
 * Block-level notice that replaces a whole page or section whose feature isn't
 * usable yet — rendered instead of the broken flow (e.g. /forgot-password), so
 * the route still answers but never fires the missing endpoint.
 */
export const ComingSoonNotice = ({
    feature,
    title = 'Coming soon',
    className,
    children,
}: ComingSoonNoticeProps) => {
    return (
        <div
            className={`rounded-xl border border-dashed border-gray-300 dark:border-gray-600 p-6 ${className ?? ''}`}
        >
            <div className="flex items-center gap-2 mb-3">
                <Tag className="text-xs">Coming soon</Tag>
            </div>
            <h4 className="mb-2">{title}</h4>
            <p className="text-sm text-gray-500">
                {featureFlag(feature).message}
            </p>
            {children}
        </div>
    )
}
