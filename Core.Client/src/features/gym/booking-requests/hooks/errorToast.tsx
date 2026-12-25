import { ApiError } from '@/core'
import { Notification, toast } from '@/kit/ui'
import type { TFunction } from 'i18next'

/** A refused move: a plain sentence plus the server's error code, so staff can report it. */
export function showBookingErrorToast(error: ApiError, t: TFunction) {
    toast.push(
        <Notification
            type="danger"
            title={t(`gym.bookings.errors.${error.code}`, {
                defaultValue: error.message,
            })}
            duration={8000}
        >
            <code dir="ltr">{error.code}</code>
        </Notification>,
        { placement: 'top-center' },
    )
}
