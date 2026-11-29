import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { ApiError } from '@/core'

/**
 * The backend's generic top-level message (e.g. "Validation failed.") tells
 * you nothing on its own — the actually-useful part is the per-field
 * `errors` map it sends alongside it. Show both instead of just the title,
 * or every 400 looks identical and undebuggable from the UI.
 */
export function showApiErrorToast(error: unknown, fallback: string) {
    if (error instanceof ApiError) {
        const fieldMessages = error.errors
            ? Object.entries(error.errors).flatMap(([field, msgs]) =>
                  msgs.map((m) => `${field}: ${m}`),
              )
            : []

        toast.push(
            <Notification
                title={error.message || fallback}
                type="danger"
                duration={fieldMessages.length ? 8000 : 4000}
            >
                {fieldMessages.length > 0 && (
                    <ul className="mt-1 text-xs list-disc list-inside">
                        {fieldMessages.map((m) => (
                            <li key={m}>{m}</li>
                        ))}
                    </ul>
                )}
            </Notification>,
            { placement: 'top-center' },
        )
        return
    }

    toast.push(<Notification title={fallback} type="danger" />, {
        placement: 'top-center',
    })
}
