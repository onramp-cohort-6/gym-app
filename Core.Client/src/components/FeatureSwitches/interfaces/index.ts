import type { InfoContent } from '@/components/InfoTip/interfaces'
import type {
    apiGetPlatformFeatures,
    FeatureSwitchItem,
} from '@/infrastructure/api/featureSwitchApi'

/** What the list endpoints resolve to. */
export type FeatureListResult = Awaited<
    ReturnType<typeof apiGetPlatformFeatures>
>

export interface UseFeatureSwitchesOptions {
    /** Loads the list; the hook only loads while `active` is true. */
    load: () => Promise<FeatureListResult>
    save: (key: string, enabled: boolean) => Promise<unknown>
    active: boolean
    /** Called after a successful change (for example to refresh the shared policy). */
    onChanged?: () => void
}

export interface FeatureSwitchesState {
    items: FeatureSwitchItem[]
    isLoading: boolean
    savingKey: string | null
    toggle: (key: string, enabled: boolean) => Promise<void>
    reload: () => Promise<void>
}

export interface FeatureSwitchListProps {
    items: FeatureSwitchItem[]
    isLoading: boolean
    savingKey: string | null
    onToggle: (key: string, enabled: boolean) => void
    /** Shown on a row whose higher level switched the feature off. */
    unavailableNote: string
    /** When given, a row whose key returns content gets an "i" icon explaining it. */
    describe?: (key: string) => InfoContent | undefined
}

export interface FeatureSwitchDrawerProps {
    isOpen: boolean
    title: string
    description: string
    unavailableNote: string
    load: () => Promise<FeatureListResult>
    save: (key: string, enabled: boolean) => Promise<unknown>
    onClose: () => void
}

export interface MemberFeaturesDrawerProps {
    workspaceId: string
    /** The member whose switches are shown; null keeps the drawer closed. */
    userId: string | null
    memberLabel: string
    onClose: () => void
}

export interface WorkspaceFeaturesDrawerProps {
    /** The organisation whose switches are shown; null keeps the drawer closed. */
    workspaceId: string | null
    workspaceName: string
    onClose: () => void
}
