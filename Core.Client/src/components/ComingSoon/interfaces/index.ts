import type { FeatureKey } from '@/configs/features.config'
import type { ReactNode } from 'react'

export interface ComingSoonBadgeProps {
    /** Which feature flag supplies the user-facing `message` for the tooltip. */
    feature: FeatureKey
    /** Badge text — "Coming soon" by default; use "Demo data" for demo views. */
    label?: string
    className?: string
    /** Set false to render the bare tag without the message tooltip. */
    tooltip?: boolean
}

export interface ComingSoonNoticeProps {
    /** Which feature flag supplies the user-facing `message` for the body text. */
    feature: FeatureKey
    /** Heading — defaults to "Coming soon". */
    title?: string
    className?: string
    /** Extra content rendered under the message (e.g. a back link). */
    children?: ReactNode
}
