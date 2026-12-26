import type { FeatureKey } from '@/configs/featureKeys'

export type TileKey =
    | 'membersToday'
    | 'checkInsToday'
    | 'bookingsToday'
    | 'overdueDues'
    | 'openReports'
    | 'comeback'

/** A tile shows only while the feature its number comes from is on. */
export interface TileRule {
    key: TileKey
    feature: FeatureKey
}

export interface Tile {
    key: TileKey
    label: string
    value: number
    note?: string
}

export interface DashboardHomeState {
    tiles: Tile[]
    isLoading: boolean
    /** The route is still a server stub that is switched off. */
    unavailable: boolean
    errorMessage: string | null
    retry: () => void
}

export interface TilesProps {
    tiles: Tile[]
}
