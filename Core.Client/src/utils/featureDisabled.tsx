import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { mutate } from 'swr'
import { ApiError } from '@/core'
import i18n from '@/locales'
import { showApiErrorToast } from '@/utils/apiErrorToast'

/** The backend's code for a request refused because its delivery service isn't active. */
export const FEATURE_DISABLED_CODE = 'Feature.Disabled'

export function isFeatureDisabledError(error: unknown): error is ApiError {
    return error instanceof ApiError && error.code === FEATURE_DISABLED_CODE
}

/**
 * Drop-in for `showApiErrorToast`: a `Feature.Disabled` refusal (the UI was stale — the API gate is
 * the truth) shows one friendly message and refreshes the policy; anything else behaves exactly as
 * before.
 */
export function showFeatureAwareErrorToast(error: unknown, fallback: string) {
    if (!isFeatureDisabledError(error)) {
        showApiErrorToast(error, fallback)
        return
    }

    void mutate((key) => Array.isArray(key) && key[0] === 'me-policy')
    toast.push(
        <Notification
            title={i18n.t('policy.featureDisabled')}
            type="warning"
        />,
        { placement: 'top-center' },
    )
}
