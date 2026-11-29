import { useCallback } from 'react'
import { useSWRConfig } from 'swr'
import { ME_POLICY_KEY } from '@/hooks/useMePolicy'
import { APP_SETTINGS_KEY } from '@/hooks/useAppSettings'

/**
 * Re-reads the SHARED copies of what the platform page changes: the signed-in user's policy (installation mode,
 * sign-up pause, MFA channels, capabilities) and the public settings (sign-up open, sign-in gate). Every platform
 * action calls it after its own section refetched, so nothing elsewhere in the app keeps showing the old state
 * until a manual reload (the policy is otherwise only revalidated on window focus).
 */
const usePlatformRefresh = () => {
    const { mutate } = useSWRConfig()

    return useCallback(
        () =>
            mutate(
                (key) =>
                    key === APP_SETTINGS_KEY ||
                    (Array.isArray(key) && key[0] === ME_POLICY_KEY),
            ),
        [mutate],
    )
}

export default usePlatformRefresh
