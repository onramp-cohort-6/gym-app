import useSWR from 'swr'
import { apiGetAppSettings } from '@/infrastructure/api/appSettingsApi'
import type { IAppSettings } from '@/domain/interfaces/IAppSettings'

/** The public `GET /settings` payload also carries `signUpOpen` (public sign-up may proceed). */
type PublicSettings = IAppSettings & { signUpOpen?: boolean }

export const APP_SETTINGS_KEY = 'app-settings-public'

/**
 * The public `GET /settings` flags, shared and cached (no sign-in needed). Used by the sign-in page
 * to decide whether the "Forgot password" link may show (`passwordResetByEmail`) and by the platform
 * screen for the sign-in gate switch. While loading or on error nothing optional is reported as on.
 */
const useAppSettings = () => {
    const { data, isLoading, mutate } = useSWR<PublicSettings | null>(
        APP_SETTINGS_KEY,
        async () =>
            ((await apiGetAppSettings()).data as PublicSettings | undefined) ??
            null,
        { revalidateOnFocus: false, shouldRetryOnError: false },
    )

    return {
        settings: data ?? null,
        isLoading,
        passwordResetByEmail: data?.passwordResetByEmail === true,
        /** The delayed MFA reset by email is available; reported as off while loading or on error. */
        mfaResetByEmail: data?.mfaResetByEmail === true,
        /** A confirmed phone number works as the sign-in identifier; reported as off while loading or on error. */
        phoneLogin: data?.phoneLogin === true,
        /** Public sign-up is open; reported as closed while loading or on error. */
        signUpOpen: data?.signUpOpen === true,
        /** Google sign-in is on (a client id is configured); reported as off while loading or on error. */
        googleSignIn: data?.googleSignIn === true && !!data.googleClientId,
        googleClientId: data?.googleClientId ?? null,
        refresh: mutate,
    }
}

export default useAppSettings
