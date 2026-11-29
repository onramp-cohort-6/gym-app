import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import { ApiError } from '@/core'

/**
 * Backend identity errors carry stable machine codes (ApiError.code) — map
 * the ones a user can act on to plain language; everything else falls back
 * to the generic field-error toast.
 */
export function showUserFormError(
    error: unknown,
    messages: Record<string, string>,
    fallback: string,
) {
    const message =
        error instanceof ApiError && error.code
            ? messages[error.code]
            : undefined
    if (message) {
        toast.push(<Notification title={message} type="danger" />, {
            placement: 'top-center',
        })
        return
    }
    showApiErrorToast(error, fallback)
}
