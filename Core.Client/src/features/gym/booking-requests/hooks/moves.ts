import { parseTimestamp } from '@/infrastructure/api/gym/dates'
import type { StaffBookingDto } from '@/infrastructure/api/gym/bookingApi'
import type { BookingMove } from '../interfaces'

/**
 * The buttons staff see for a booking. The API contract does not list the allowed moves, so this is the
 * client's choice; the server has the last word and answers `Booking.InvalidStatusMove`.
 */
export function movesFor(
    booking: StaffBookingDto,
    now: Date = new Date(),
): BookingMove[] {
    switch (booking.status) {
        case 'Requested':
            return [
                { kind: 'approve', target: 'Approved' },
                { kind: 'reject', target: 'Rejected' },
            ]
        case 'Approved': {
            const cancel: BookingMove = { kind: 'cancel', target: 'Cancelled' }
            // Attendance makes sense only once the session has started.
            if (parseTimestamp(booking.startsAt) > now) return [cancel]
            return [
                { kind: 'attended', target: 'Attended' },
                { kind: 'noShow', target: 'NoShow' },
                cancel,
            ]
        }
        case 'CancelRequested':
            return [
                { kind: 'acceptCancel', target: 'Cancelled' },
                { kind: 'keep', target: 'Approved' },
            ]
        case 'Attended':
            return [{ kind: 'noShow', target: 'NoShow' }]
        case 'NoShow':
            return [{ kind: 'attended', target: 'Attended' }]
        default:
            return []
    }
}
