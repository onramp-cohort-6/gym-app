import { useMemo } from 'react'
import { useTranslation } from 'react-i18next'
import useSWR from 'swr'
import { useScopeEpoch } from '@/auth/sessionLifecycle'
import { FEATURE_KEYS } from '@/configs/featureKeys'
import { ApiError, NotImplementedError } from '@/core'
import { useMePolicy } from '@/hooks/useMePolicy'
import { apiGetGymDashboard } from '@/infrastructure/api/gym/gymAdminApi'
import { useSessionUser } from '@/store/authStore'
import type { GymDashboardDto } from '@/infrastructure/api/gym/gymAdminApi'
import type { DashboardHomeState, Tile, TileRule } from '../interfaces'

const TILES: TileRule[] = [
    { key: 'membersToday', feature: FEATURE_KEYS.gymCheckIn },
    { key: 'checkInsToday', feature: FEATURE_KEYS.gymCheckIn },
    { key: 'bookingsToday', feature: FEATURE_KEYS.gymServices },
    { key: 'overdueDues', feature: FEATURE_KEYS.gymAccounting },
    { key: 'openReports', feature: FEATURE_KEYS.gymReports },
    { key: 'comeback', feature: FEATURE_KEYS.gymComeback },
]

/** The gym's numbers for today. Read again whenever the window gets the focus back. */
export default function useDashboardHome(): DashboardHomeState {
    const { t } = useTranslation()
    const { features } = useMePolicy()
    const userId = useSessionUser((state) => state.user.userId)
    const workspaceId = useSessionUser((state) => state.user.workspaceId)
    const epoch = useScopeEpoch()

    // The key carries the gym and the session scope, so another gym's numbers are never shown.
    const { data, error, isLoading, mutate } = useSWR<GymDashboardDto, unknown>(
        ['gym-dashboard', userId, workspaceId ?? null, epoch],
        () => apiGetGymDashboard(),
        { shouldRetryOnError: false },
    )

    const tiles = useMemo<Tile[]>(() => {
        if (!data) return []
        return TILES.filter(({ feature }) => features.includes(feature)).map(
            ({ key }) => ({
                key,
                label: t(`gym.dashboard.${key}`),
                ...(key === 'comeback'
                    ? {
                          value: data.comebackReturned,
                          note: t('gym.dashboard.comebackNote', {
                              tracked: data.comebackTracking,
                          }),
                      }
                    : { value: data[key] }),
            }),
        )
    }, [data, features, t])

    const failed = Boolean(error) && !data
    return {
        tiles,
        isLoading,
        unavailable: error instanceof NotImplementedError,
        errorMessage: failed
            ? error instanceof ApiError && error.message
                ? error.message
                : t('gym.dashboard.loadFailed')
            : null,
        retry: () => void mutate(),
    }
}
