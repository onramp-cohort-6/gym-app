import { createElement, useState } from 'react'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import useAppSettings from '@/hooks/useAppSettings'
import usePlatformRefresh from './usePlatformRefresh'
import { apiUpdateAppSettings } from '@/infrastructure/api/appSettingsApi'
import type { SignInGateState } from '../interfaces'

/**
 * The S9 sign-in gate switch (`forceEmailVerificationAtSignIn`). The backend command also needs the other
 * two settings, so the current values are sent back unchanged.
 */
const useSignInGate = (): SignInGateState => {
    const { settings, isLoading, refresh } = useAppSettings()
    const [isSaving, setSaving] = useState(false)
    const refreshShared = usePlatformRefresh()

    const setGate = async (on: boolean) => {
        if (!settings) return
        setSaving(true)
        try {
            await apiUpdateAppSettings({
                requireEmailVerification: settings.requireEmailVerification,
                mfaFeatureEnabled: settings.mfaFeatureEnabled,
                forceEmailVerificationAtSignIn: on,
            })
            await refresh()
            await refreshShared()
            toast.push(
                createElement(Notification, {
                    title: on
                        ? 'Sign-in verification is now required'
                        : 'Sign-in verification is no longer required',
                    type: 'success',
                }),
            )
        } catch (err) {
            showApiErrorToast(err, 'Could not change the setting')
        } finally {
            setSaving(false)
        }
    }

    return {
        gateSettingsLoaded: !isLoading && settings !== null,
        verificationRequired: settings?.requireEmailVerification === true,
        gateOn: settings?.forceEmailVerificationAtSignIn === true,
        isGateSaving: isSaving,
        setSignInGate: setGate,
    }
}

export default useSignInGate
